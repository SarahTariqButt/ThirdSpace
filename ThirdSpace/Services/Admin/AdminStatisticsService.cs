using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ThirdSpace.Data;
using ThirdSpace.Services.Caching;
using HomePost = ThirdSpace.Models.Home.Post;
using CommunityPost = ThirdSpace.Models.Communities.Post;

namespace ThirdSpace.Services.Admin
{
    /// <summary>
    /// Aggregates real SQL Server data for the Admin dashboard.
    /// Only global, non-private aggregates are cached.
    /// </summary>
    public class AdminStatisticsService : IAdminStatisticsService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly ILogger<AdminStatisticsService> _logger;

        private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(3);

        public AdminStatisticsService(
            ApplicationDbContext context,
            IMemoryCache cache,
            ILogger<AdminStatisticsService> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        public async Task<AdminDashboardSummary> GetDashboardSummaryAsync()
        {
            if (_cache.TryGetValue(
                    CacheKeys.AdminStatistics,
                    out AdminDashboardSummary? cached) &&
                cached != null)
            {
                return cached;
            }

            var users = await _context.Users
                .AsNoTracking()
                .OrderByDescending(u => u.JoinedAt)
                .ThenByDescending(u => u.Id)
                .Take(8)
                .ToListAsync();

            var userIds = users.Select(u => u.Id).ToList();

            var roleRows = await _context.UserRoles
                .AsNoTracking()
                .Where(r => userIds.Contains(r.UserId))
                .Join(
                    _context.Roles.AsNoTracking(),
                    ur => ur.RoleId,
                    r => r.Id,
                    (ur, r) => new { ur.UserId, r.Name })
                .ToListAsync();

            var recentRegistrations = users.Select(u => new AdminRecentUser
            {
                Id = u.Id,
                Name = string.IsNullOrWhiteSpace(u.Name) ? u.UserName ?? "" : u.Name,
                UserName = u.UserName ?? string.Empty,
                Email = u.Email ?? string.Empty,
                ProfilePicture = u.ProfilePicture,
                JoinedAt = u.JoinedAt,
                IsSuspended = u.IsSuspended,
                Role = string.Join(
                    ", ",
                    roleRows
                        .Where(r => r.UserId == u.Id && r.Name != null)
                        .Select(r => r.Name!)
                        .OrderBy(n => n == AdminRoleManager.AdminRole ? 0 : 1))
            }).ToList();

            var homePosts = await _context.HomePosts
                .AsNoTracking()
                .Include(p => p.User)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(8)
                .ToListAsync();

            var communityPosts = await _context.CommunityPosts
                .AsNoTracking()
                .Include(p => p.User)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(8)
                .ToListAsync();

            var recentPosts = homePosts.Select(p => new AdminRecentPost
            {
                Id = p.Id,
                Source = "Home",
                Content = p.Content,
                ImagePath = p.ImagePath,
                AuthorName = DisplayName(p.User),
                AuthorProfilePicture = p.User?.ProfilePicture,
                CreatedAt = p.CreatedAt
            })
            .Concat(communityPosts.Select(p => new AdminRecentPost
            {
                Id = p.Id,
                Source = "Community",
                Content = FormatCommunityPost(p),
                ImagePath = null,
                AuthorName = DisplayName(p.User),
                AuthorProfilePicture = p.User?.ProfilePicture,
                CreatedAt = p.CreatedAt
            }))
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Take(8)
            .ToList();

            var summary = new AdminDashboardSummary
            {
                TotalUsers = await _context.Users.CountAsync(),
                TotalPosts = await _context.HomePosts.CountAsync()
                           + await _context.CommunityPosts.CountAsync(),
                TotalCommunities = await _context.Communities.CountAsync(),
                TotalComments = await AdminInteractionHelper
                    .CountCommentsAsync(_context, _logger),
                RecentRegistrations = recentRegistrations,
                RecentPosts = recentPosts
            };

            _cache.Set(
                CacheKeys.AdminStatistics,
                summary,
                new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(CacheLifetime));

            return summary;
        }

        internal static string DisplayName(Models.User? user)
        {
            if (user == null)
                return "Unknown";

            return string.IsNullOrWhiteSpace(user.Name)
                ? user.UserName ?? "Unknown"
                : user.Name;
        }

        internal static string FormatCommunityPost(CommunityPost post)
        {
            var title = post.Title?.Trim() ?? "";
            var body = post.Body?.Trim() ?? "";

            if (string.IsNullOrEmpty(body))
                return title;

            if (string.IsNullOrEmpty(title))
                return body;

            return $"{title}: {body}";
        }
    }
}
