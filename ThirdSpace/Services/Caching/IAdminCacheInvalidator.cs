namespace ThirdSpace.Services.Caching
{
    /// <summary>
    /// Invalidates shared read-heavy cache entries after data mutations.
    /// Never caches user-specific private information.
    /// </summary>
    public interface IAdminCacheInvalidator
    {
        void InvalidateStatistics();

        void InvalidateCommunities();

        void InvalidateAll();
    }
}
