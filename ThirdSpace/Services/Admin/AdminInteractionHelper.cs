using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;

namespace ThirdSpace.Services.Admin
{
    /// <summary>
    /// The live database also contains interaction tables introduced by
    /// post-interaction migrations (PostComments, PostLikes, legacy
    /// HomePostComments/HomePostLikes/CommunityPostLikes and
    /// PostActivityNotifications). They are accessed via parameterized,
    /// asynchronous SQL so no duplicate EF models or schema changes are
    /// introduced, and so databases without those tables remain supported.
    /// </summary>
    public static class AdminInteractionHelper
    {
        private static bool IsMissingTableOrNonRelational(Exception ex)
        {
            if (ex is InvalidOperationException)
                return true;

            if (ex is SqlException sql && sql.Number == 208)
                return true;

            if (ex.InnerException is SqlException inner && inner.Number == 208)
                return true;

            return false;
        }

        private static async Task<int> TryCountAsync(
            ApplicationDbContext db,
            string sql,
            ILogger? logger = null)
        {
            try
            {
                var connection = db.Database.GetDbConnection();
                var wasClosed = connection.State != System.Data.ConnectionState.Open;

                if (wasClosed)
                    await connection.OpenAsync();

                try
                {
                    await using var command = connection.CreateCommand();
                    command.CommandText = sql;

                    var result = await command.ExecuteScalarAsync();
                    return result == null || result == DBNull.Value
                        ? 0
                        : Convert.ToInt32(result);
                }
                finally
                {
                    if (wasClosed)
                        await connection.CloseAsync();
                }
            }
            catch (Exception ex) when (IsMissingTableOrNonRelational(ex))
            {
                logger?.LogDebug(
                    "Skipping optional interaction table count: {Message}",
                    ex.Message);
                return 0;
            }
        }

        private static async Task TryExecuteAsync(
            ApplicationDbContext db,
            FormattableString sql,
            ILogger? logger = null)
        {
            try
            {
                await db.Database.ExecuteSqlInterpolatedAsync(sql);
            }
            catch (Exception ex) when (IsMissingTableOrNonRelational(ex))
            {
                logger?.LogDebug(
                    "Skipping optional interaction table statement: {Message}",
                    ex.Message);
            }
        }

        public static async Task<int> CountCommentsAsync(
            ApplicationDbContext db,
            ILogger? logger = null)
        {
            // PostComments and HomePostComments are distinct tables, so
            // summing them never double-counts the same record.
            var modern = await TryCountAsync(
                db,
                "SELECT COUNT(*) FROM PostComments",
                logger);

            var legacy = await TryCountAsync(
                db,
                "SELECT COUNT(*) FROM HomePostComments",
                logger);

            return modern + legacy;
        }

        public static async Task<Dictionary<string, int>> GetLikeCountsAsync(
            ApplicationDbContext db,
            ILogger? logger = null)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);

            await TryReadCountsAsync(
                db,
                counts,
                "SELECT HomePostId AS PostId, COUNT(*) AS Total FROM PostLikes WHERE HomePostId IS NOT NULL GROUP BY HomePostId",
                "home",
                logger);

            await TryReadCountsAsync(
                db,
                counts,
                "SELECT CommunityPostId AS PostId, COUNT(*) AS Total FROM PostLikes WHERE CommunityPostId IS NOT NULL GROUP BY CommunityPostId",
                "community",
                logger);

            await TryReadCountsAsync(
                db,
                counts,
                "SELECT PostId, COUNT(*) AS Total FROM HomePostLikes GROUP BY PostId",
                "home",
                logger);

            await TryReadCountsAsync(
                db,
                counts,
                "SELECT PostId, COUNT(*) AS Total FROM CommunityPostLikes GROUP BY PostId",
                "community",
                logger);

            return counts;
        }

        public static async Task<Dictionary<string, int>> GetCommentCountsAsync(
            ApplicationDbContext db,
            ILogger? logger = null)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);

            await TryReadCountsAsync(
                db,
                counts,
                "SELECT HomePostId AS PostId, COUNT(*) AS Total FROM PostComments WHERE HomePostId IS NOT NULL GROUP BY HomePostId",
                "home",
                logger);

            await TryReadCountsAsync(
                db,
                counts,
                "SELECT CommunityPostId AS PostId, COUNT(*) AS Total FROM PostComments WHERE CommunityPostId IS NOT NULL GROUP BY CommunityPostId",
                "community",
                logger);

            await TryReadCountsAsync(
                db,
                counts,
                "SELECT PostId, COUNT(*) AS Total FROM HomePostComments GROUP BY PostId",
                "home",
                logger);

            return counts;
        }

        private static async Task TryReadCountsAsync(
            ApplicationDbContext db,
            Dictionary<string, int> counts,
            string sql,
            string source,
            ILogger? logger)
        {
            try
            {
                var connection = db.Database.GetDbConnection();
                var wasClosed = connection.State != System.Data.ConnectionState.Open;

                if (wasClosed)
                    await connection.OpenAsync();

                try
                {
                    await using var command = connection.CreateCommand();
                    command.CommandText = sql;

                    await using var reader = await command.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        var key = $"{source}:{reader.GetInt32(0)}";
                        var total = reader.GetInt32(1);
                        counts[key] = counts.TryGetValue(key, out var existing)
                            ? existing + total
                            : total;
                    }
                }
                finally
                {
                    if (wasClosed)
                        await connection.CloseAsync();
                }
            }
            catch (Exception ex) when (IsMissingTableOrNonRelational(ex))
            {
                logger?.LogDebug(
                    "Skipping optional interaction table counts: {Message}",
                    ex.Message);
            }
        }

        public static Task DeleteHomePostInteractionsAsync(
            ApplicationDbContext db,
            int postId,
            ILogger? logger = null)
        {
            return DeletePostInteractionsAsync(
                db,
                postId,
                "home",
                logger);
        }

        public static Task DeleteCommunityPostInteractionsAsync(
            ApplicationDbContext db,
            int postId,
            ILogger? logger = null)
        {
            return DeletePostInteractionsAsync(
                db,
                postId,
                "community",
                logger);
        }

        private static async Task DeletePostInteractionsAsync(
            ApplicationDbContext db,
            int postId,
            string source,
            ILogger? logger)
        {
            // All foreign keys to posts are NO_ACTION, so child rows must
            // be removed explicitly before the post itself. SQL identifiers
            // are constants here; only postId is parameterized.
            if (source == "home")
            {
                await TryExecuteAsync(
                    db,
                    $"DELETE FROM PostComments WHERE HomePostId = {postId}",
                    logger);

                await TryExecuteAsync(
                    db,
                    $"DELETE FROM PostLikes WHERE HomePostId = {postId}",
                    logger);

                await TryExecuteAsync(
                    db,
                    $"DELETE FROM HomePostComments WHERE PostId = {postId}",
                    logger);

                await TryExecuteAsync(
                    db,
                    $"DELETE FROM HomePostLikes WHERE PostId = {postId}",
                    logger);

                await TryExecuteAsync(
                    db,
                    $"DELETE FROM PostActivityNotifications WHERE PostId = {postId} AND Kind LIKE 'home-%'",
                    logger);
            }
            else
            {
                await TryExecuteAsync(
                    db,
                    $"DELETE FROM PostComments WHERE CommunityPostId = {postId}",
                    logger);

                await TryExecuteAsync(
                    db,
                    $"DELETE FROM PostLikes WHERE CommunityPostId = {postId}",
                    logger);

                await TryExecuteAsync(
                    db,
                    $"DELETE FROM CommunityPostLikes WHERE PostId = {postId}",
                    logger);

                await TryExecuteAsync(
                    db,
                    $"DELETE FROM PostActivityNotifications WHERE PostId = {postId} AND (Kind IS NULL OR Kind NOT LIKE 'home-%')",
                    logger);
            }
        }
    }
}
