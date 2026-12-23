using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;
using ThirdSpace.Services.Caching;
using ThirdSpace.Models.Communities;

namespace ThirdSpace.Services.Admin
{
    /// <summary>
    /// Deletes a community with its memberships, posts and post interactions.
    /// User accounts are never deleted.
    /// </summary>
    public class AdminCommunityDeletionService : IAdminCommunityDeletionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IAdminCacheInvalidator _cacheInvalidator;
        private readonly ILogger<AdminCommunityDeletionService> _logger;

        public AdminCommunityDeletionService(
            ApplicationDbContext context,
            IAdminCacheInvalidator cacheInvalidator,
            ILogger<AdminCommunityDeletionService> logger)
        {
            _context = context;
            _cacheInvalidator = cacheInvalidator;
            _logger = logger;
        }

        public async Task<(bool Success, string Message)> DeleteCommunityAsync(int id)
        {
            var community = await _context.Communities
                .Include(c => c.Posts)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (community == null)
                return (false, "Community not found.");

            try
            {
                var postIds = community.Posts.Select(p => p.Id).ToList();

                foreach (var postId in postIds)
                {
                    await AdminInteractionHelper
                        .DeleteCommunityPostInteractionsAsync(
                            _context, postId, _logger);
                }

                var members = await _context.CommunityMembers
                    .Where(m => m.CommunityId == id)
                    .ToListAsync();

                _context.CommunityMembers.RemoveRange(members);
                _context.CommunityPosts.RemoveRange(community.Posts);
                _context.Communities.Remove(community);

                await _context.SaveChangesAsync();

                _cacheInvalidator.InvalidateAll();
                return (true, "Community deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to delete community {CommunityId}.",
                    id);

                return (false, "Unable to delete this community.");
            }
        }
    }
}
