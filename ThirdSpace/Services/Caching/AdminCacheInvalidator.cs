using Microsoft.Extensions.Caching.Memory;

namespace ThirdSpace.Services.Caching
{
    public class AdminCacheInvalidator : IAdminCacheInvalidator
    {
        private readonly IMemoryCache _cache;

        public AdminCacheInvalidator(IMemoryCache cache)
        {
            _cache = cache;
        }

        public void InvalidateStatistics()
        {
            _cache.Remove(CacheKeys.AdminStatistics);
        }

        public void InvalidateCommunities()
        {
            _cache.Remove(CacheKeys.AdminCommunities);
            _cache.Remove(CacheKeys.PopularCommunities);
        }

        public void InvalidateAll()
        {
            InvalidateStatistics();
            InvalidateCommunities();
        }
    }
}
