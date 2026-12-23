using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Data;
using ThirdSpace.Data;
using ThirdSpace.Models;
using ThirdSpace.Models.Home;
using ThirdSpace.Models.Communities;

namespace ThirdSpace.Areas.Admin.Controllers;

[Area("Admin")]
[Route("Admin")]
public class AdminController : Controller
{
    private const string DashboardStatsCacheKey = "ThirdSpace.Admin.DashboardStats";
    private readonly ApplicationDbContext _db;
    private readonly UserManager<User> _users;
    private readonly SignInManager<User> _signIn;
    private readonly IMemoryCache _cache;
    private readonly IWebHostEnvironment _environment;

    public AdminController(ApplicationDbContext db, UserManager<User> users,
        SignInManager<User> signIn, IMemoryCache cache,
        IWebHostEnvironment environment)
    {
        _db = db;
        _users = users;
        _signIn = signIn;
        _cache = cache;
        _environment = environment;
    }

    [AllowAnonymous, HttpGet("Login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Admin"))
            return RedirectToAction(nameof(Dashboard));
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [AllowAnonymous, HttpPost("Login"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ModelState.AddModelError(string.Empty, "Enter your administrator email and password.");
            return View();
        }

        var user = await _users.FindByEmailAsync(email.Trim());
        if (user == null || user.IsSuspended || !await _users.IsInRoleAsync(user, "Admin"))
        {
            ModelState.AddModelError(string.Empty, "Invalid administrator credentials.");
            return View();
        }

        var result = await _signIn.PasswordSignInAsync(user, password, false, lockoutOnFailure: true);
        if (result.Succeeded)
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Dashboard));

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "This account is temporarily locked." : "Invalid administrator credentials.");
        return View();
    }

    [Authorize(Policy = "AdminOnly"), HttpGet("Dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        if (!_cache.TryGetValue(DashboardStatsCacheKey, out AdminDashboardStats? stats) || stats == null)
        {
            stats = new AdminDashboardStats
            {
                TotalUsers = await _users.Users.CountAsync(),
                TotalHomePosts = await _db.HomePosts.CountAsync(),
                TotalCommunityPosts = await _db.CommunityPosts.CountAsync(),
                TotalCommunities = await _db.Communities.CountAsync(),
                TotalComments = await _db.PostComments.CountAsync()
            };
            _cache.Set(DashboardStatsCacheKey, stats, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2),
                SlidingExpiration = TimeSpan.FromSeconds(45)
            });
        }

        // Build a real seven-day activity series from both home and community posts.
        // CreatedAt values are stored in UTC, so the chart uses UTC calendar days consistently.
        var today = DateTime.UtcNow.Date;
        var firstDay = today.AddDays(-6);
        var homeDaily = await _db.HomePosts.AsNoTracking()
            .Where(p => p.CreatedAt >= firstDay && p.CreatedAt < today.AddDays(1))
            .GroupBy(p => p.CreatedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync();
        var communityDaily = await _db.CommunityPosts.AsNoTracking()
            .Where(p => p.CreatedAt >= firstDay && p.CreatedAt < today.AddDays(1))
            .GroupBy(p => p.CreatedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync();

        var dailyCounts = homeDaily.ToDictionary(x => x.Day, x => x.Count);
        foreach (var item in communityDaily)
            dailyCounts[item.Day] = dailyCounts.GetValueOrDefault(item.Day) + item.Count;

        var vm = new AdminDashboardViewModel
        {
            TotalUsers = stats.TotalUsers,
            TotalHomePosts = stats.TotalHomePosts,
            TotalCommunityPosts = stats.TotalCommunityPosts,
            TotalCommunities = stats.TotalCommunities,
            TotalComments = stats.TotalComments,
            RecentUsers = await _users.Users.AsNoTracking()
                .OrderByDescending(u => u.JoinedAt).Take(6).ToListAsync(),
            Activity = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    var day = firstDay.AddDays(offset);
                    return new AdminActivityPoint
                    {
                        Date = day,
                        Label = day.ToString("MMM d"),
                        Count = dailyCounts.GetValueOrDefault(day)
                    };
                }).ToList()
        };

        return View(vm);
    }

    [Authorize(Policy = "AdminOnly"), HttpGet("Users")]
    public async Task<IActionResult> Users(string? search, string? status)
    {
        var query = _users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => (u.Name != null && u.Name.Contains(term)) ||
                (u.UserName != null && u.UserName.Contains(term)) ||
                (u.Email != null && u.Email.Contains(term)));
        }
        if (string.Equals(status, "suspended", StringComparison.OrdinalIgnoreCase))
            query = query.Where(u => u.IsSuspended);
        else if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
            query = query.Where(u => !u.IsSuspended);

        var users = await query.OrderBy(u => u.Name).ThenBy(u => u.Email).ToListAsync();
        var rows = new List<AdminUserRow>();
        foreach (var user in users)
            rows.Add(new AdminUserRow(user, string.Join(", ", await _users.GetRolesAsync(user))));
        ViewBag.Search = search;
        ViewBag.Status = status;
        return View("~/Areas/Admin/Views/Users/Index.cshtml", rows);
    }

    [Authorize(Policy = "AdminOnly"), HttpGet("Users/{id}")]
    public async Task<IActionResult> UserDetails(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();
        var homePosts = await _db.HomePosts.AsNoTracking().Where(p => p.UserId == id)
            .OrderByDescending(p => p.CreatedAt).Take(10).ToListAsync();
        var communityPosts = await _db.CommunityPosts.AsNoTracking().Include(p => p.Community)
            .Where(p => p.UserId == id).OrderByDescending(p => p.CreatedAt).Take(10).ToListAsync();
        var memberships = await _db.CommunityMembers.AsNoTracking().Include(m => m.Community)
            .Where(m => m.UserId == id).OrderByDescending(m => m.JoinedAt).ToListAsync();
        var vm = new AdminUserDetailsViewModel
        {
            User = user,
            Roles = string.Join(", ", await _users.GetRolesAsync(user)),
            HomePosts = homePosts,
            CommunityPosts = communityPosts,
            Memberships = memberships,
            TotalHomePosts = await _db.HomePosts.CountAsync(p => p.UserId == id),
            TotalCommunityPosts = await _db.CommunityPosts.CountAsync(p => p.UserId == id),
            TotalMemberships = memberships.Count,
            Appeals = await _db.AccountAppeals.AsNoTracking()
                .Where(a => a.UserId == id)
                .OrderByDescending(a => a.SubmittedAt)
                .Take(20)
                .ToListAsync()
        };
        return View("~/Areas/Admin/Views/Users/UserDetails.cshtml", vm);
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Users/{id}/Suspend"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Suspend(string id, string? reason)
    {
        var currentId = _users.GetUserId(User);
        if (string.IsNullOrWhiteSpace(id) || id == currentId)
            return BadRequest("You cannot suspend your own account.");
        var target = await _users.FindByIdAsync(id);
        if (target == null) return NotFound();
        if (await _users.IsInRoleAsync(target, "Admin"))
        {
            var activeAdmins = await _users.GetUsersInRoleAsync("Admin");
            if (activeAdmins.Count(u => !u.IsSuspended) <= 1)
                return BadRequest("The last active administrator cannot be suspended.");
        }
        target.IsSuspended = true;
        target.SuspendedAt = DateTime.UtcNow;
        target.SuspensionReason = string.IsNullOrWhiteSpace(reason)
            ? "Your account was suspended by the ThirdSpace administration team."
            : reason.Trim();
        if (target.SuspensionReason.Length > 1000)
            target.SuspensionReason = target.SuspensionReason[..1000];
        await _users.UpdateSecurityStampAsync(target);
        var result = await _users.UpdateAsync(target);
        if (!result.Succeeded) return BadRequest(string.Join("; ", result.Errors.Select(e => e.Description)));
        InvalidateDashboardStats();
        return RedirectToAction(nameof(Users));
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Users/{id}/Restore"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(string id)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var target = await _users.FindByIdAsync(id);
        if (target == null) return NotFound();

        // Keep the last suspension reason/date as audit history. A future suspension
        // will replace them with the new event's details.
        target.IsSuspended = false;
        var pendingAppeals = await _db.AccountAppeals
            .Where(a => a.UserId == target.Id && a.Status == "Pending").ToListAsync();
        var reviewedAt = DateTime.UtcNow;
        foreach (var appeal in pendingAppeals)
        {
            appeal.Status = "Approved";
            appeal.AdminResponse = "Your account was restored by the administration team.";
            appeal.ReviewedAt = reviewedAt;
            appeal.ReviewedByUserId = _users.GetUserId(User);
        }

        await _users.UpdateSecurityStampAsync(target);
        var result = await _users.UpdateAsync(target);
        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            return BadRequest(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        InvalidateDashboardStats();
        return RedirectToAction(nameof(Users));
    }


    [Authorize(Policy = "AdminOnly"), HttpGet("Appeals")]
    public async Task<IActionResult> Appeals(string? status = "Pending")
    {
        var query = _db.AccountAppeals.AsNoTracking().Include(a => a.User).AsQueryable();
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            query = query.Where(a => a.Status == status);
        ViewBag.Status = status ?? "Pending";
        var appeals = await query.OrderByDescending(a => a.SubmittedAt).ToListAsync();
        return View("~/Areas/Admin/Views/Appeals/Index.cshtml", appeals);
    }

    [Authorize(Policy = "AdminOnly"), HttpGet("Appeals/{id:int}")]
    public async Task<IActionResult> AppealDetails(int id)
    {
        var appeal = await _db.AccountAppeals.AsNoTracking()
            .Include(a => a.User).Include(a => a.ReviewedByUser)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (appeal == null) return NotFound();
        ViewBag.UserAppealHistory = await _db.AccountAppeals.AsNoTracking()
            .Where(a => a.UserId == appeal.UserId && a.Id != appeal.Id)
            .OrderByDescending(a => a.SubmittedAt)
            .Take(10)
            .ToListAsync();
        return View("~/Areas/Admin/Views/Appeals/Details.cshtml", appeal);
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Appeals/{id:int}/Approve"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveAppeal(int id, string? adminResponse)
    {
        if ((adminResponse?.Length ?? 0) > 2000)
            return BadRequest("The response cannot exceed 2,000 characters.");

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var appeal = await _db.AccountAppeals.Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (appeal == null) return NotFound();
        if (appeal.Status != "Pending")
            return BadRequest("This appeal has already been reviewed.");

        appeal.Status = "Approved";
        appeal.AdminResponse = string.IsNullOrWhiteSpace(adminResponse)
            ? "Your appeal was approved. Your account has been restored."
            : adminResponse.Trim();
        appeal.ReviewedAt = DateTime.UtcNow;
        appeal.ReviewedByUserId = _users.GetUserId(User);

        // Preserve SuspensionReason/SuspendedAt for audit history.
        appeal.User.IsSuspended = false;
        await _users.UpdateSecurityStampAsync(appeal.User);
        var userUpdate = await _users.UpdateAsync(appeal.User);
        if (!userUpdate.Succeeded)
        {
            await transaction.RollbackAsync();
            return BadRequest(string.Join("; ", userUpdate.Errors.Select(e => e.Description)));
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        InvalidateDashboardStats();
        TempData["AppealMessage"] = "Appeal approved and the account has been restored.";
        return RedirectToAction(nameof(AppealDetails), new { id });
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Appeals/{id:int}/Reject"), ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectAppeal(int id, string? adminResponse)
    {
        if (string.IsNullOrWhiteSpace(adminResponse) || adminResponse.Trim().Length > 2000)
        {
            TempData["AppealError"] = "Please provide a rejection reason of no more than 2,000 characters.";
            return RedirectToAction(nameof(AppealDetails), new { id });
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var appeal = await _db.AccountAppeals.FirstOrDefaultAsync(a => a.Id == id);
        if (appeal == null) return NotFound();
        if (appeal.Status != "Pending")
            return BadRequest("This appeal has already been reviewed.");

        appeal.Status = "Rejected";
        appeal.AdminResponse = adminResponse.Trim();
        appeal.ReviewedAt = DateTime.UtcNow;
        appeal.ReviewedByUserId = _users.GetUserId(User);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["AppealMessage"] = "Appeal rejected. The account remains suspended.";
        return RedirectToAction(nameof(AppealDetails), new { id });
    }


    [Authorize(Policy = "AdminOnly"), HttpGet("Posts")]
    public async Task<IActionResult> Posts(string? search, string? source)
    {
        IQueryable<ThirdSpace.Models.Home.Post> homeQuery = _db.HomePosts.AsNoTracking()
            .Include(p => p.User).Include(p => p.Likes).Include(p => p.Comments);
        IQueryable<ThirdSpace.Models.Communities.Post> communityQuery = _db.CommunityPosts.AsNoTracking()
            .Include(p => p.User).Include(p => p.Community).Include(p => p.Likes).Include(p => p.Comments);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            homeQuery = homeQuery.Where(p => p.Content.Contains(term) || (p.User != null && (p.User.Name != null && p.User.Name.Contains(term) || p.User.UserName != null && p.User.UserName.Contains(term))));
            communityQuery = communityQuery.Where(p => p.Title.Contains(term) || (p.Body != null && p.Body.Contains(term)) ||
                (p.User != null && (p.User.Name != null && p.User.Name.Contains(term) || p.User.UserName != null && p.User.UserName.Contains(term))) || (p.Community != null && p.Community.Name.Contains(term)));
        }
        var showHome = string.IsNullOrWhiteSpace(source) || source.Equals("all", StringComparison.OrdinalIgnoreCase) || source.Equals("home", StringComparison.OrdinalIgnoreCase);
        var showCommunity = string.IsNullOrWhiteSpace(source) || source.Equals("all", StringComparison.OrdinalIgnoreCase) || source.Equals("community", StringComparison.OrdinalIgnoreCase);
        ViewBag.HomePosts = showHome ? await homeQuery.OrderByDescending(p => p.CreatedAt).ToListAsync() : new List<ThirdSpace.Models.Home.Post>();
        ViewBag.CommunityPosts = showCommunity ? await communityQuery.OrderByDescending(p => p.CreatedAt).ToListAsync() : new List<ThirdSpace.Models.Communities.Post>();
        ViewBag.Search = search;
        ViewBag.Source = source ?? "all";
        return View("~/Areas/Admin/Views/Posts/Index.cshtml");
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Posts/Home/{id}/Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHomePost(int id)
    {
        var post = await _db.HomePosts.FirstOrDefaultAsync(p => p.Id == id);
        if (post == null) return NotFound();
        var comments = await _db.PostComments.Where(c => c.HomePostId == id).ToListAsync();
        var likes = await _db.PostLikes.Where(l => l.HomePostId == id).ToListAsync();
        var imagePath = post.ImagePath;
        _db.PostComments.RemoveRange(comments);
        _db.PostLikes.RemoveRange(likes);
        _db.HomePosts.Remove(post);
        await _db.SaveChangesAsync();
        await DeleteLocalPostImageIfUnreferencedAsync(imagePath);
        InvalidateDashboardStats();
        return RedirectToAction(nameof(Posts));
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Posts/Community/{id}/Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCommunityPost(int id)
    {
        var post = await _db.CommunityPosts.FirstOrDefaultAsync(p => p.Id == id);
        if (post == null) return NotFound();
        var comments = await _db.PostComments.Where(c => c.CommunityPostId == id).ToListAsync();
        var likes = await _db.PostLikes.Where(l => l.CommunityPostId == id).ToListAsync();
        _db.PostComments.RemoveRange(comments);
        _db.PostLikes.RemoveRange(likes);
        _db.CommunityPosts.Remove(post);
        await _db.SaveChangesAsync();
        InvalidateDashboardStats();
        _cache.Remove("ThirdSpace.Admin.CommunityList");
        return RedirectToAction(nameof(Posts));
    }

    [Authorize(Policy = "AdminOnly"), HttpGet("Communities")]
    public async Task<IActionResult> Communities(string? search)
    {
        const string cacheKey = "ThirdSpace.Admin.CommunityList";
        if (!_cache.TryGetValue(cacheKey, out List<Community>? allCommunities) || allCommunities == null)
        {
            allCommunities = await _db.Communities.AsNoTracking().Include(c => c.Creator)
                .Include(c => c.Members).Include(c => c.Posts).OrderBy(c => c.Name).ToListAsync();
            _cache.Set(cacheKey, allCommunities, TimeSpan.FromMinutes(1));
        }
        var communities = allCommunities.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            communities = communities.Where(c => c.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (c.Creator?.Name?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }
        ViewBag.Search = search;
        return View("~/Areas/Admin/Views/Communities/Index.cshtml", communities.ToList());
    }

    [Authorize(Policy = "AdminOnly"), HttpGet("Communities/{id}")]
    public async Task<IActionResult> CommunityDetails(int id)
    {
        var community = await _db.Communities.AsNoTracking()
            .Include(c => c.Creator).Include(c => c.Members).ThenInclude(m => m.User)
            .Include(c => c.Posts).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (community == null) return NotFound();
        return View("~/Areas/Admin/Views/Communities/Details.cshtml", community);
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Communities/{id}/Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCommunity(int id)
    {
        var community = await _db.Communities.Include(c => c.Posts).Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (community == null) return NotFound();
        var postIds = community.Posts.Select(p => p.Id).ToList();
        var comments = await _db.PostComments.Where(c => c.CommunityPostId != null && postIds.Contains(c.CommunityPostId.Value)).ToListAsync();
        var likes = await _db.PostLikes.Where(l => l.CommunityPostId != null && postIds.Contains(l.CommunityPostId.Value)).ToListAsync();
        _db.PostComments.RemoveRange(comments);
        _db.PostLikes.RemoveRange(likes);
        _db.CommunityMembers.RemoveRange(community.Members);
        _db.CommunityPosts.RemoveRange(community.Posts);
        _db.Communities.Remove(community);
        await _db.SaveChangesAsync();
        InvalidateDashboardStats();
        _cache.Remove("ThirdSpace.Admin.CommunityList");
        return RedirectToAction(nameof(Communities));
    }

    [Authorize(Policy = "AdminOnly"), HttpGet("Settings")]
    public async Task<IActionResult> Settings()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        return View("~/Areas/Admin/Views/Settings/Index.cshtml", user);
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Settings"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSettings(string? name, string? email)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();
        var cleanName = (name ?? string.Empty).Trim();
        var cleanEmail = (email ?? string.Empty).Trim();
        if (cleanName.Length > 100 || string.IsNullOrWhiteSpace(cleanEmail) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(cleanEmail))
        {
            TempData["SettingsError"] = "Enter a valid display name and email address.";
            return RedirectToAction(nameof(Settings));
        }
        user.Name = cleanName;
        if (!string.Equals(user.Email, cleanEmail, StringComparison.OrdinalIgnoreCase))
        {
            var existing = await _users.FindByEmailAsync(cleanEmail);
            if (existing != null && existing.Id != user.Id)
            {
                TempData["SettingsError"] = "That email address is already in use.";
                return RedirectToAction(nameof(Settings));
            }
            var emailResult = await _users.SetEmailAsync(user, cleanEmail);
            if (!emailResult.Succeeded)
            {
                TempData["SettingsError"] = string.Join("; ", emailResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Settings));
            }

        }
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            TempData["SettingsError"] = string.Join("; ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Settings));
        }
        await _signIn.RefreshSignInAsync(user);
        _cache.Remove("ThirdSpace.Admin.CommunityList");
        TempData["SettingsSaved"] = "Profile settings updated.";
        return RedirectToAction(nameof(Settings));
    }

    [Authorize(Policy = "AdminOnly"), HttpPost("Logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Login));
    }

    private void InvalidateDashboardStats() => _cache.Remove(DashboardStatsCacheKey);

    private async Task DeleteLocalPostImageIfUnreferencedAsync(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath) || string.IsNullOrWhiteSpace(_environment.WebRootPath) ||
            !imagePath.StartsWith("~/uploads/posts/", StringComparison.OrdinalIgnoreCase))
            return;
        var relative = imagePath[2..].Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_environment.WebRootPath, relative));
        var uploadsRoot = Path.GetFullPath(Path.Combine(_environment.WebRootPath, "uploads", "posts"));
        if (!fullPath.StartsWith(uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;

        var referencedByHome = await _db.HomePosts.AnyAsync(p => p.ImagePath == imagePath);
        if (!referencedByHome && System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }
}

public sealed class AdminDashboardStats
{
    public int TotalUsers { get; set; }
    public int TotalHomePosts { get; set; }
    public int TotalCommunityPosts { get; set; }
    public int TotalCommunities { get; set; }
    public int TotalComments { get; set; }
}

public sealed class AdminActivityPoint
{
    public DateTime Date { get; set; }
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public sealed class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalHomePosts { get; set; }
    public int TotalCommunityPosts { get; set; }
    public int TotalPosts => TotalHomePosts + TotalCommunityPosts;
    public int TotalCommunities { get; set; }
    public int TotalComments { get; set; }
    public List<AdminActivityPoint> Activity { get; set; } = new();
    public List<User> RecentUsers { get; set; } = new();
    public List<ThirdSpace.Models.Home.Post> RecentHomePosts { get; set; } = new();
    public List<ThirdSpace.Models.Communities.Post> RecentCommunityPosts { get; set; } = new();
}

public sealed record AdminUserRow(User User, string Roles);

public sealed class AdminUserDetailsViewModel
{
    public User User { get; set; } = null!;
    public string Roles { get; set; } = string.Empty;
    public List<ThirdSpace.Models.Home.Post> HomePosts { get; set; } = new();
    public List<ThirdSpace.Models.Communities.Post> CommunityPosts { get; set; } = new();
    public List<CommunityMember> Memberships { get; set; } = new();
    public int TotalHomePosts { get; set; }
    public int TotalCommunityPosts { get; set; }
    public int TotalMemberships { get; set; }
    public List<AccountAppeal> Appeals { get; set; } = new();
}
