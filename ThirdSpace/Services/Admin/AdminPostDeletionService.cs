using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;
using ThirdSpace.Helpers;
using ThirdSpace.Services.Caching;
using CommunityPost = ThirdSpace.Models.Communities.Post;
using HomePost = ThirdSpace.Models.Home.Post;

namespace ThirdSpace.Services.Admin
{
    /// <summary>
    /// Deletes a single post together with its likes, comments, notifications
    /// and unreferenced physical image, without touching user accounts.
    /// </summary>
    public class AdminPostDeletionService : IAdminPostDeletionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IAdminCacheInvalidator _cacheInvalidator;
        private readonly ILogger<AdminPostDeletionService> _logger;

        public AdminPostDeletionService(
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            IAdminCacheInvalidator cacheInvalidator,
            ILogger<AdminPostDeletionService> logger)
        {
            _context = context;
            _environment = environment;
            _cacheInvalidator = cacheInvalidator;
            _logger = logger;
        }

        public async Task<(bool Success, string Message)> DeleteHomePostAsync(int id)
        {
            var post = await _context.HomePosts
                .FirstOrDefaultAsync(p => p.Id == id);

            if (post == null)
                return (false, "Post not found.");

            var imagePath = post.ImagePath;

            try
            {
                await AdminInteractionHelper
                    .DeleteHomePostInteractionsAsync(_context, id, _logger);

                _context.HomePosts.Remove(post);
                await _context.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(imagePath))
                {
                    await PostImageHelper.DeleteUnreferencedPostImageAsync(
                        imagePath,
                        _context,
                        _environment,
                        excludedPostId: null,
                        _logger);
                }

                _cacheInvalidator.InvalidateAll();
                return (true, "Post deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unable to delete home post {PostId}.", id);
                return (false, "Unable to delete this post.");
            }
        }

        public async Task<(bool Success, string Message)> DeleteCommunityPostAsync(int id)
        {
            var post = await _context.CommunityPosts
                .FirstOrDefaultAsync(p => p.Id == id);

            if (post == null)
                return (false, "Community post not found.");

            try
            {
                await AdminInteractionHelper
                    .DeleteCommunityPostInteractionsAsync(_context, id, _logger);

                _context.CommunityPosts.Remove(post);
                await _context.SaveChangesAsync();

                _cacheInvalidator.InvalidateAll();
                return (true, "Community post deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unable to delete community post {PostId}.", id);
                return (false, "Unable to delete this community post.");
            }
        }
    }
}
