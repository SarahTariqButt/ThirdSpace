
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ThirdSpace.Models;
using ThirdSpace.Interfaces;
using ThirdSpace.Helpers;
using ThirdSpace.Data;
using ThirdSpace.Models.Home;
using ThirdSpace.ViewModels;
using ThirdSpace.Security;

namespace ThirdSpace.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        private readonly IHomePostRepository
            _homePostRepository;

        private readonly UserManager<User>
            _userManager;

        private readonly IWebHostEnvironment
            _environment;

        private readonly ApplicationDbContext
            _context;

        private readonly IMemoryCache _cache;
        private readonly IAuthorizationService _authorization;


        // DEPENDENCY INJECTION
        public HomeController(
            ILogger<HomeController> logger,
            IHomePostRepository homePostRepository,
            UserManager<User> userManager,
            IWebHostEnvironment environment,
            ApplicationDbContext context,
            IMemoryCache cache,
            IAuthorizationService authorization)
        {
            _logger = logger;

            _homePostRepository = homePostRepository;

            _userManager = userManager;

            _environment = environment;

            _context = context;
            _cache = cache;
            _authorization = authorization;
        }




        // ==========================================
        // LIKE / UNLIKE HOME AND COMMUNITY POSTS
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLike(int postId, string postType)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            bool isCommunity = postType == "community";

            if (postType != "home" && !isCommunity)
                return BadRequest();

            bool postExists = isCommunity
                ? await _context.CommunityPosts.AnyAsync(p => p.Id == postId)
                : await _context.HomePosts.AnyAsync(p => p.Id == postId);

            if (!postExists)
                return NotFound();

            var existingLike = await _context.PostLikes.FirstOrDefaultAsync(l =>
                l.UserId == userId &&
                (isCommunity
                    ? l.CommunityPostId == postId
                    : l.HomePostId == postId));

            bool liked = existingLike == null;

            if (liked)
            {
                _context.PostLikes.Add(
                    new ThirdSpace.Models.Home.PostLike
                    {
                        HomePostId = isCommunity ? null : postId,
                        CommunityPostId = isCommunity ? postId : null,
                        UserId = userId,
                        CreatedAt = DateTime.UtcNow
                    });
            }
            else
            {
                _context.PostLikes.Remove(existingLike!);
            }

            await _context.SaveChangesAsync();

            int count = await _context.PostLikes.CountAsync(l =>
                isCommunity
                    ? l.CommunityPostId == postId
                    : l.HomePostId == postId);

            return Json(new
            {
                success = true,
                liked,
                count
            });
        }


        // ==========================================
        // PEOPLE WHO LIKED A HOME OR COMMUNITY POST
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> LikedBy(int postId, string postType)
        {
            if (postId <= 0 || (postType != "home" && postType != "community"))
                return BadRequest(new { success = false, message = "Invalid post." });

            var postExists = postType == "home"
                ? await _context.HomePosts.AnyAsync(p => p.Id == postId)
                : await _context.CommunityPosts.AnyAsync(p => p.Id == postId);
            if (!postExists) return NotFound(new { success = false, message = "Post not found." });

            // Community post likers are visible only to members of that community.
            if (postType == "community")
            {
                var communityId = await _context.CommunityPosts
                    .Where(p => p.Id == postId)
                    .Select(p => p.CommunityId)
                    .SingleAsync();
                var userId = _userManager.GetUserId(User);
                var isMember = !string.IsNullOrEmpty(userId) && await _context.CommunityMembers
                    .AnyAsync(m => m.CommunityId == communityId && m.UserId == userId);
                if (!isMember) return Forbid();
            }

            var users = await _context.PostLikes.AsNoTracking()
                .Where(l => postType == "home" ? l.HomePostId == postId : l.CommunityPostId == postId)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new
                {
                    l.UserId,
                    Name = l.User.Name ?? l.User.UserName ?? "ThirdSpace User",
                    l.User.ProfilePicture,
                    l.CreatedAt
                })
                .ToListAsync();

            return Json(new
            {
                success = true,
                users = users.Select(u => new
                {
                    id = u.UserId,
                    name = u.Name,
                    avatar = string.IsNullOrWhiteSpace(u.ProfilePicture) ? null : Url.Content(u.ProfilePicture),
                    likedAt = u.CreatedAt.ToLocalTime().ToString("dd MMM yyyy, hh:mm tt")
                })
            });
        }


        // ==========================================
        // ADD COMMENT TO HOME AND COMMUNITY POSTS
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(
            int postId,
            string content,
            string postType)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            content = (content ?? string.Empty).Trim();

            if (content.Length == 0 || content.Length > 1000)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Comment must contain between 1 and 1000 characters."
                });
            }

            bool isCommunity = postType == "community";

            if (postType != "home" && !isCommunity)
                return BadRequest();

            bool postExists = isCommunity
                ? await _context.CommunityPosts.AnyAsync(p => p.Id == postId)
                : await _context.HomePosts.AnyAsync(p => p.Id == postId);

            if (!postExists)
                return NotFound();

            var comment = new ThirdSpace.Models.Home.PostComment
            {
                HomePostId = isCommunity ? null : postId,
                CommunityPostId = isCommunity ? postId : null,
                UserId = user.Id,
                Content = content,
                CreatedAt = DateTime.UtcNow
            };

            _context.PostComments.Add(comment);

            await _context.SaveChangesAsync();
            _cache.Remove("ThirdSpace.Admin.DashboardStats");

            int count = await _context.PostComments.CountAsync(c =>
                isCommunity
                    ? c.CommunityPostId == postId
                    : c.HomePostId == postId);

            return Json(new
            {
                success = true,
                id = comment.Id,
                content = comment.Content,
                author = user.Name ?? user.UserName ?? "User",
                avatar = string.IsNullOrWhiteSpace(user.ProfilePicture) ? null : Url.Content(user.ProfilePicture),
                createdAt = comment.CreatedAt.ToString("O"),
                count
            });
        }


        // ==========================================
        // DELETE OWN COMMENT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int commentId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var comment = await _context.PostComments
                .FirstOrDefaultAsync(c => c.Id == commentId);

            if (comment == null)
                return NotFound();

            var isAdmin = (await _authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded;
            if (comment.UserId != userId && !isAdmin)
                return Forbid();

            int? homePostId = comment.HomePostId;
            int? communityPostId = comment.CommunityPostId;

            _context.PostComments.Remove(comment);

            await _context.SaveChangesAsync();
            _cache.Remove("ThirdSpace.Admin.DashboardStats");

            int count = homePostId.HasValue
                ? await _context.PostComments.CountAsync(
                    c => c.HomePostId == homePostId)
                : await _context.PostComments.CountAsync(
                    c => c.CommunityPostId == communityPostId);

            return Json(new
            {
                success = true,
                count
            });
        }




        // EDIT OWN COMMENT (or moderate as Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComment(int commentId, string content)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            content = (content ?? string.Empty).Trim();
            if (content.Length == 0 || content.Length > 1000)
                return BadRequest(new { success = false, message = "Comment must contain between 1 and 1000 characters." });

            var comment = await _context.PostComments.FirstOrDefaultAsync(c => c.Id == commentId);
            if (comment == null) return NotFound();
            var isAdmin = (await _authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded;
            if (comment.UserId != user.Id && !isAdmin) return Forbid();

            comment.Content = content;
            await _context.SaveChangesAsync();
            return Json(new { success = true, content = comment.Content });
        }

        // EDIT OWN HOME OR COMMUNITY POST (or moderate as Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPost(int postId, string postType, string? content, string? title, string? body)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var isAdmin = (await _authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded;

            if (postType == "home")
            {
                var post = await _context.HomePosts.FirstOrDefaultAsync(p => p.Id == postId);
                if (post == null) return NotFound();
                if (!isAdmin && !(await _authorization.AuthorizeAsync(User, new PostOwnershipResource(post.UserId), "CanEditOwnPost")).Succeeded) return Forbid();
                var updatedContent = (content ?? string.Empty).Trim();
                if (updatedContent.Length > 5000) return BadRequest(new { success = false, message = "Post text cannot exceed 5000 characters." });
                if (updatedContent.Length == 0 && string.IsNullOrWhiteSpace(post.ImagePath))
                    return BadRequest(new { success = false, message = "Write something or keep an image." });
                post.Content = updatedContent;
            }
            else if (postType == "community")
            {
                var post = await _context.CommunityPosts.FirstOrDefaultAsync(p => p.Id == postId);
                if (post == null) return NotFound();
                if (!isAdmin && !(await _authorization.AuthorizeAsync(User, new PostOwnershipResource(post.UserId), "CanEditOwnPost")).Succeeded) return Forbid();
                var updatedTitle = (title ?? string.Empty).Trim();
                var updatedBody = (body ?? string.Empty).Trim();
                if (updatedTitle.Length == 0 || updatedTitle.Length > 200 || updatedBody.Length > 10000)
                    return BadRequest(new { success = false, message = "Enter a title (up to 200 characters) and body (up to 10000 characters)." });
                post.Title = updatedTitle;
                post.Body = updatedBody;
            }
            else return BadRequest();

            await _context.SaveChangesAsync();
            _cache.Remove("ThirdSpace.Admin.DashboardStats");
            return Json(new { success = true, postType });
        }

        // DELETE OWN HOME OR COMMUNITY POST (or moderate as Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePost(int postId, string postType)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var isAdmin = (await _authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded;

            if (postType == "home")
            {
                var post = await _context.HomePosts.FirstOrDefaultAsync(p => p.Id == postId);
                if (post == null) return NotFound();
                if (!isAdmin && !(await _authorization.AuthorizeAsync(User, new PostOwnershipResource(post.UserId), "CanDeleteOwnPost")).Succeeded) return Forbid();
                var likes = await _context.PostLikes.Where(l => l.HomePostId == postId).ToListAsync();
                var comments = await _context.PostComments.Where(c => c.HomePostId == postId).ToListAsync();
                _context.PostLikes.RemoveRange(likes);
                _context.PostComments.RemoveRange(comments);
                _context.HomePosts.Remove(post);
            }
            else if (postType == "community")
            {
                var post = await _context.CommunityPosts.FirstOrDefaultAsync(p => p.Id == postId);
                if (post == null) return NotFound();
                if (!isAdmin && !(await _authorization.AuthorizeAsync(User, new PostOwnershipResource(post.UserId), "CanDeleteOwnPost")).Succeeded) return Forbid();
                var likes = await _context.PostLikes.Where(l => l.CommunityPostId == postId).ToListAsync();
                var comments = await _context.PostComments.Where(c => c.CommunityPostId == postId).ToListAsync();
                _context.PostLikes.RemoveRange(likes);
                _context.PostComments.RemoveRange(comments);
                _context.CommunityPosts.Remove(post);
            }
            else return BadRequest();

            await _context.SaveChangesAsync();
            _cache.Remove("ThirdSpace.Admin.DashboardStats");
            return Json(new { success = true });
        }



        // Dedicated full-page editing screens for posts and comments.
        [HttpGet]
        public async Task<IActionResult> EditPostPage(int postId, string postType, string? returnUrl = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var isAdmin = (await _authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded;

            var model = new EditPostPageViewModel
            {
                PostId = postId,
                PostType = postType,
                ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index))
            };

            if (postType == "home")
            {
                var post = await _context.HomePosts.AsNoTracking()
                    .Include(p => p.User).FirstOrDefaultAsync(p => p.Id == postId);
                if (post == null) return NotFound();
                if (!isAdmin && !(await _authorization.AuthorizeAsync(User, new PostOwnershipResource(post.UserId), "CanEditOwnPost")).Succeeded) return Forbid();

                model.Content = post.Content;
                model.ExistingImagePath = post.ImagePath;
                model.AuthorName = post.User?.Name ?? post.User?.UserName ?? "ThirdSpace User";
                model.AuthorAvatar = post.User?.ProfilePicture;
            }
            else if (postType == "community")
            {
                var post = await _context.CommunityPosts.AsNoTracking()
                    .Include(p => p.User).Include(p => p.Community)
                    .FirstOrDefaultAsync(p => p.Id == postId);
                if (post == null) return NotFound();
                if (!isAdmin && !(await _authorization.AuthorizeAsync(User, new PostOwnershipResource(post.UserId), "CanEditOwnPost")).Succeeded) return Forbid();

                model.Title = post.Title;
                model.Body = post.Body;
                model.CommunityName = post.Community?.Name;
                model.AuthorName = post.User?.Name ?? post.User?.UserName ?? "ThirdSpace User";
                model.AuthorAvatar = post.User?.ProfilePicture;
            }
            else return BadRequest();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SavePostPage(EditPostPageViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var isAdmin = (await _authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded;
            model.ReturnUrl = Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : Url.Action(nameof(Index));

            if (model.PostType == "home")
            {
                var post = await _context.HomePosts.Include(p => p.User)
                    .FirstOrDefaultAsync(p => p.Id == model.PostId);
                if (post == null) return NotFound();
                if (!isAdmin && !(await _authorization.AuthorizeAsync(User, new PostOwnershipResource(post.UserId), "CanEditOwnPost")).Succeeded) return Forbid();

                // Display-only data always comes from the database.
                model.ExistingImagePath = post.ImagePath;
                model.AuthorName = post.User?.Name ?? post.User?.UserName ?? "ThirdSpace User";
                model.AuthorAvatar = post.User?.ProfilePicture;
                model.Content = (model.Content ?? string.Empty).Trim();

                bool hasReplacement = model.ReplacementImage != null;
                bool keepsExisting = !model.RemoveImage && !string.IsNullOrWhiteSpace(post.ImagePath);

                if (model.RemoveImage && hasReplacement)
                    ModelState.AddModelError(nameof(model.ReplacementImage), "Choose either replace or remove, not both.");
                if (model.Content.Length == 0 && !keepsExisting && !hasReplacement)
                    ModelState.AddModelError(nameof(model.Content), "Write something or keep/add a picture.");

                if (!ModelState.IsValid) return View("EditPostPage", model);

                string? finalImagePath = model.RemoveImage ? null : post.ImagePath;
                if (model.ReplacementImage != null)
                {
                    try
                    {
                        finalImagePath = await ImageUploadHelper.SaveImageAsync(
                            model.ReplacementImage, _environment, "posts");
                    }
                    catch (InvalidDataException ex)
                    {
                        ModelState.AddModelError(nameof(model.ReplacementImage), ex.Message);
                        return View("EditPostPage", model);
                    }
                }

                post.Content = model.Content;
                post.ImagePath = finalImagePath;
            }
            else if (model.PostType == "community")
            {
                var post = await _context.CommunityPosts.Include(p => p.User)
                    .Include(p => p.Community).FirstOrDefaultAsync(p => p.Id == model.PostId);
                if (post == null) return NotFound();
                if (!isAdmin && !(await _authorization.AuthorizeAsync(User, new PostOwnershipResource(post.UserId), "CanEditOwnPost")).Succeeded) return Forbid();

                model.CommunityName = post.Community?.Name;
                model.AuthorName = post.User?.Name ?? post.User?.UserName ?? "ThirdSpace User";
                model.AuthorAvatar = post.User?.ProfilePicture;
                model.Title = (model.Title ?? string.Empty).Trim();
                model.Body = (model.Body ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(model.Title))
                    ModelState.AddModelError(nameof(model.Title), "A post title is required.");

                if (!ModelState.IsValid) return View("EditPostPage", model);

                post.Title = model.Title;
                post.Body = model.Body;
            }
            else return BadRequest();

            await _context.SaveChangesAsync();
            _cache.Remove("ThirdSpace.Admin.DashboardStats");
            _cache.Remove("ThirdSpace.Admin.CommunityList");
            return LocalRedirect(model.ReturnUrl ?? Url.Action(nameof(Index))!);
        }

        [HttpGet]
        public async Task<IActionResult> EditCommentPage(int commentId, string? returnUrl = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var comment = await _context.PostComments.AsNoTracking().Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == commentId);
            if (comment == null) return NotFound();
            var isAdmin = (await _authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded;
            if (comment.UserId != user.Id && !isAdmin) return Forbid();

            return View(new EditCommentPageViewModel
            {
                CommentId = comment.Id,
                Content = comment.Content,
                AuthorName = comment.User?.Name ?? comment.User?.UserName ?? "ThirdSpace User",
                AuthorAvatar = comment.User?.ProfilePicture,
                ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index))
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveCommentPage(EditCommentPageViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var comment = await _context.PostComments.Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == model.CommentId);
            if (comment == null) return NotFound();
            var isAdmin = (await _authorization.AuthorizeAsync(User, "AdminOnly")).Succeeded;
            if (comment.UserId != user.Id && !isAdmin) return Forbid();

            model.AuthorName = comment.User?.Name ?? comment.User?.UserName ?? "ThirdSpace User";
            model.AuthorAvatar = comment.User?.ProfilePicture;
            model.Content = (model.Content ?? string.Empty).Trim();
            model.ReturnUrl = Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl : Url.Action(nameof(Index));

            if (model.Content.Length == 0)
                ModelState.AddModelError(nameof(model.Content), "A comment cannot be empty.");
            if (!ModelState.IsValid) return View("EditCommentPage", model);

            comment.Content = model.Content;
            await _context.SaveChangesAsync();
            _cache.Remove("ThirdSpace.Admin.DashboardStats");
            return LocalRedirect(model.ReturnUrl ?? Url.Action(nameof(Index))!);
        }

        // HOME FEED
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
                return Challenge();

            var acceptedFriendIds = await _context.FriendRequests
                .Where(r => r.Status == "Accepted" &&
                    (r.SenderId == user.Id || r.ReceiverId == user.Id))
                .Select(r => r.SenderId == user.Id ? r.ReceiverId : r.SenderId)
                .ToListAsync();

            acceptedFriendIds.Add(user.Id);

            var posts = await _context.HomePosts
                .AsNoTracking()
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments).ThenInclude(c => c.User)
                .Where(p => acceptedFriendIds.Contains(p.UserId))
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var now = DateTime.UtcNow;


            // GET ONLY ACTIVE STORIES
            var stories = await _context.Stories

                .AsNoTracking()

                .Include(s => s.User)

                .Where(s => s.ExpiresAt > now)

                .OrderBy(s => s.UserId == user.Id ? 0 : 1)

                .ThenByDescending(s => s.CreatedAt)

                .ToListAsync();


            ViewBag.Stories = stories;

            ViewBag.CurrentUser = user;

            return View(posts);
        }


        // CREATE HOME POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePost(
            string? content,
            IFormFile? image)
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
                return Challenge();

            content = content?.Trim() ?? "";


            // VALIDATE POST
            if (string.IsNullOrWhiteSpace(content) &&
                (image == null || image.Length == 0))
            {
                TempData["Error"] =
                    "Please write something or select an image.";

                return RedirectToAction(nameof(Index));
            }

            if (content.Length > 5000)
            {
                TempData["Error"] =
                    "Post cannot exceed 5000 characters.";

                return RedirectToAction(nameof(Index));
            }

            string? imagePath = null;


            // UPLOAD OPTIONAL POST IMAGE
            if (image != null && image.Length > 0)
            {
                try
                {
                    imagePath = await ImageUploadHelper
                        .SaveImageAsync(
                            image,
                            _environment,
                            "posts");
                }
                catch (InvalidDataException ex)
                {
                    TempData["Error"] = ex.Message;

                    return RedirectToAction(nameof(Index));
                }
            }


            // CREATE POST
            var post = new ThirdSpace.Models.Home.Post
            {
                Content = content,

                ImagePath = imagePath,

                UserId = user.Id,

                CreatedAt = DateTime.UtcNow
            };


            try
            {
                await _homePostRepository
                    .AddAsync(post);

                await _homePostRepository
                    .SaveAsync();
                _cache.Remove("ThirdSpace.Admin.DashboardStats");

                TempData["Success"] =
                    "Post published successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to create post.");

                TempData["Error"] =
                    "Unable to publish your post.";
            }

            return RedirectToAction(nameof(Index));
        }


        // CREATE STORY
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(25 * 1024 * 1024)]
        public async Task<IActionResult> CreateStory(
            IFormFile? media)
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
                return Challenge();


            if (media == null || media.Length == 0)
            {
                TempData["Error"] =
                    "Please select a photo or video.";

                return RedirectToAction(nameof(Index));
            }


            try
            {
                // SAVE STORY MEDIA
                var mediaPath = await MediaUploadHelper
                    .SaveStoryAsync(
                        media,
                        _environment);


                var now = DateTime.UtcNow;


                // CREATE STORY RECORD
                var story = new Story
                {
                    MediaPath = mediaPath,

                    UserId = user.Id,

                    CreatedAt = now,

                    ExpiresAt = now.AddHours(24)
                };


                // SAVE STORY TO DATABASE
                _context.Stories.Add(story);

                await _context.SaveChangesAsync();


                TempData["Success"] =
                    "Your story has been published.";
            }
            catch (InvalidDataException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to create story.");

                TempData["Error"] =
                    "Unable to publish your story.";
            }


            return RedirectToAction(nameof(Index));
        }


        // DELETE OWN STORY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteStory(int id)
        {
            var userId = _userManager
                .GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();


            // ENSURE STORY BELONGS TO CURRENT USER
            var story = await _context.Stories

                .FirstOrDefaultAsync(s =>
                    s.Id == id &&
                    s.UserId == userId);


            if (story == null)
                return NotFound();


            _context.Stories.Remove(story);

            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Story deleted successfully.";


            return RedirectToAction(nameof(Index));
        }


        public IActionResult Privacy()
        {
            return View();
        }


        [AllowAnonymous]
        [ResponseCache(
    Duration = 0,
    Location = ResponseCacheLocation.None,
    NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
