
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Models;
using ThirdSpace.Interfaces;
using ThirdSpace.Helpers;
using ThirdSpace.Data;
using ThirdSpace.Models.Home;

using HomePost = ThirdSpace.Models.Home.Post;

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


        // DEPENDENCY INJECTION
        public HomeController(
            ILogger<HomeController> logger,
            IHomePostRepository homePostRepository,
            UserManager<User> userManager,
            IWebHostEnvironment environment,
            ApplicationDbContext context)
        {
            _logger = logger;

            _homePostRepository = homePostRepository;

            _userManager = userManager;

            _environment = environment;

            _context = context;
        }


        // HOME FEED
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
                return Challenge();

            var posts = await _homePostRepository
                .GetAllAsync();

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

            if (content.Length > 2000)
            {
                TempData["Error"] =
                    "Post cannot exceed 2000 characters.";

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
            var post = new HomePost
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
