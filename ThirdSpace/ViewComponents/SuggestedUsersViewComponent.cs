
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ThirdSpace.Data;
using ThirdSpace.Models;

namespace ThirdSpace.ViewComponents
{
    public class SuggestedUsersViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        private readonly UserManager<User> _userManager;

        private readonly IMemoryCache _cache;

        private readonly ILogger<SuggestedUsersViewComponent>
            _logger;


        // CACHE ENTRY
        private sealed record SuggestedUsersCacheEntry(
            string[] UserIds,
            string[] ConnectedUserIds);


        // DEPENDENCY INJECTION
        public SuggestedUsersViewComponent(
            ApplicationDbContext context,
            UserManager<User> userManager,
            IMemoryCache cache,
            ILogger<SuggestedUsersViewComponent> logger)
        {
            _context = context;

            _userManager = userManager;

            _cache = cache;

            _logger = logger;
        }


        public async Task<IViewComponentResult> InvokeAsync(
            int count = 5)
        {
            var userId = _userManager
                .GetUserId(HttpContext.User);


            if (string.IsNullOrEmpty(userId) ||
                count <= 0)
            {
                return View(new List<User>());
            }


            // SEPARATE CACHE FOR EACH USER AND COUNT
            var cacheKey =
                $"SuggestedUsers:{userId}:{count}";


            // ALWAYS CHECK CURRENT FRIENDSHIP STATUS
            var connectedUserIds = await _context.FriendRequests

                .AsNoTracking()

                .Where(r =>

                    (r.SenderId == userId ||
                     r.ReceiverId == userId) &&

                    (r.Status == "Pending" ||
                     r.Status == "Accepted"))

                .Select(r =>

                    r.SenderId == userId
                        ? r.ReceiverId
                        : r.SenderId)

                .Distinct()

                .ToListAsync();


            var currentConnections = connectedUserIds

                .OrderBy(id => id, StringComparer.Ordinal)

                .ToArray();


            // CHECK IN-MEMORY CACHE
            if (_cache.TryGetValue<SuggestedUsersCacheEntry>(
                cacheKey,
                out var cachedEntry) &&
                cachedEntry != null)
            {
                // CHECK WHETHER FRIENDSHIPS HAVE CHANGED
                bool connectionsChanged =
                    !cachedEntry.ConnectedUserIds
                        .SequenceEqual(currentConnections);


                if (!connectionsChanged)
                {
                    // LOAD CURRENT USER INFORMATION
                    // WITHOUT CACHING IDENTITY OBJECTS
                    var cachedUsers = await _userManager.Users

                        .AsNoTracking()

                        .Where(u =>

                            u.Id != userId &&

                            cachedEntry.UserIds.Contains(u.Id) &&

                            !connectedUserIds.Contains(u.Id))

                        .ToListAsync();


                    // ENSURE CACHED USERS STILL EXIST
                    if (cachedUsers.Count ==
                        cachedEntry.UserIds.Length)
                    {
                        var usersById = cachedUsers
                            .ToDictionary(u => u.Id);


                        var orderedUsers = cachedEntry.UserIds

                            .Select(id => usersById[id])

                            .ToList();


                        _logger.LogInformation(
                            "CACHE HIT: Suggested user IDs retrieved from memory.");


                        return View(orderedUsers);
                    }
                }


                // REMOVE OUTDATED SUGGESTIONS
                _cache.Remove(cacheKey);


                _logger.LogInformation(
                    "CACHE INVALIDATED: Suggested users have changed.");
            }


            // CACHE MISS
            _logger.LogInformation(
                "CACHE MISS: Suggested users retrieved from SQL Server.");


            // RETRIEVE NEW SUGGESTIONS
            var suggestedUsers = await _userManager.Users

                .AsNoTracking()

                .Where(u =>

                    u.Id != userId &&

                    !connectedUserIds.Contains(u.Id))

                .OrderByDescending(u => u.JoinedAt)

                .ThenBy(u => u.Id)

                .Take(count)

                .ToListAsync();


            // STORE ONLY USER IDS
            var cacheEntry = new SuggestedUsersCacheEntry(

                suggestedUsers
                    .Select(u => u.Id)
                    .ToArray(),

                currentConnections

            );


            // CACHE FOR TWO MINUTES
            var cacheOptions = new MemoryCacheEntryOptions()

                .SetAbsoluteExpiration(
                    TimeSpan.FromMinutes(2));


            _cache.Set(
                cacheKey,
                cacheEntry,
                cacheOptions);


            return View(suggestedUsers);
        }
    }
}
