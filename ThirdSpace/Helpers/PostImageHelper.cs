using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;

namespace ThirdSpace.Helpers
{
    /// <summary>
    /// Safely removes a physical post image from wwwroot only when no
    /// database record still references the same stored path.
    /// </summary>
    public static class PostImageHelper
    {
        private const string PostUploadPrefix = "uploads/posts/";

        public static async Task DeleteUnreferencedPostImageAsync(
            string? storedPath,
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            int? excludedPostId = null,
            ILogger? logger = null)
        {
            var relativePath = ResolveSafeRelativePath(storedPath);

            if (relativePath == null)
                return;

            // NEVER DELETE A FILE THAT ANOTHER POST STILL USES
            bool stillReferenced = await context.HomePosts
                .AsNoTracking()
                .AnyAsync(p => p.ImagePath == storedPath &&
                               p.Id != excludedPostId);

            if (stillReferenced)
                return;

            var webRoot = environment.WebRootPath
                ?? Path.Combine(environment.ContentRootPath, "wwwroot");

            var rootFullPath = Path.GetFullPath(webRoot);

            var rootPrefix = rootFullPath
                .TrimEnd(Path.DirectorySeparatorChar)
                + Path.DirectorySeparatorChar;

            var physicalPath = Path.GetFullPath(
                Path.Combine(
                    rootFullPath,
                    relativePath.Replace(
                        '/',
                        Path.DirectorySeparatorChar)));

            if (!physicalPath.StartsWith(
                    rootPrefix,
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                if (System.IO.File.Exists(physicalPath))
                {
                    System.IO.File.Delete(physicalPath);
                }
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException)
            {
                logger?.LogWarning(
                    ex,
                    "Unable to delete unreferenced post image {Path}.",
                    relativePath);
            }
        }

        /// <summary>
        /// Accepts only application-relative paths inside
        /// ~/uploads/posts/ and rejects path traversal attempts.
        /// Returns the normalized relative path (without ~/).
        /// </summary>
        public static string? ResolveSafeRelativePath(string? storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath))
                return null;

            var normalized = storedPath
                .Trim()
                .Replace('\\', '/');

            string relativePath;

            if (normalized.StartsWith(
                    "~/",
                    StringComparison.Ordinal))
            {
                relativePath = normalized[2..];
            }
            else if (normalized.StartsWith(
                         "/",
                         StringComparison.Ordinal) &&
                     !normalized.StartsWith(
                         "//",
                         StringComparison.Ordinal))
            {
                relativePath = normalized[1..];
            }
            else
            {
                return null;
            }

            if (!relativePath.StartsWith(
                    PostUploadPrefix,
                    StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (relativePath.Length <= PostUploadPrefix.Length ||
                relativePath.Contains("..") ||
                relativePath.Contains("//"))
            {
                return null;
            }

            return relativePath;
        }
    }
}
