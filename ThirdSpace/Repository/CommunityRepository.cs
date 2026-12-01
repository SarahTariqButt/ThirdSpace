
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;
using ThirdSpace.Data;
using ThirdSpace.Interfaces;
using ThirdSpace.Models.Communities;

namespace ThirdSpace.Repositories
{
    public class CommunityRepository
        : Repository<Community>, ICommunityRepository
    {
        private readonly IMemoryCache _cache;

        private readonly ILogger<CommunityRepository> _logger;

        private const string PopularCommunitiesCacheKey =
            "Communities_Popular";


        // DEPENDENCY INJECTION
        public CommunityRepository(
            ApplicationDbContext context,
            IMemoryCache cache,
            ILogger<CommunityRepository> logger)
            : base(context)
        {
            _cache = cache;

            _logger = logger;
        }


        // GET ALL COMMUNITIES
        public new async Task<List<Community>> GetAllAsync()
        {
            return await _dbSet

                .OrderBy(c => c.Name)

                .ToListAsync();
        }


        // GENERIC REPOSITORY IMPLEMENTATION
        async Task<IEnumerable<Community>>
            IRepository<Community>.GetAllAsync()
        {
            return await GetAllAsync();
        }


        // GET COMMUNITY BY ID
        public override async Task<Community?> GetByIdAsync(
            int id)
        {
            return await _dbSet

                .Include(c => c.Creator)

                .Include(c => c.Members)

                .Include(c => c.Posts)
                    .ThenInclude(p => p.User)

                .FirstOrDefaultAsync(c => c.Id == id);
        }


        // GET USER'S JOINED COMMUNITIES
        public async Task<List<Community>>
            GetJoinedCommunitiesAsync(string userId)
        {
            return await _context.CommunityMembers

                .Where(m => m.UserId == userId)

                .Select(m => m.Community)

                .OrderBy(c => c.Name)

                .ToListAsync();
        }


        // GET POPULAR COMMUNITIES WITH IN-MEMORY CACHE
        public async Task<List<Community>>
            GetPopularCommunitiesAsync(int count = 5)
        {
            if (count <= 0)
                return new List<Community>();


            // CHECK CACHE
            if (_cache.TryGetValue<string>(
                PopularCommunitiesCacheKey,
                out var cachedJson) &&
                cachedJson != null)
            {
                var cachedCommunities =
                    JsonSerializer.Deserialize<List<Community>>(
                        cachedJson);

                if (cachedCommunities != null)
                {
                    _logger.LogInformation(
                        "CACHE HIT: Popular communities retrieved from memory.");

                    return cachedCommunities
                        .Take(count)
                        .ToList();
                }
            }


            // CACHE MISS
            _logger.LogInformation(
                "CACHE MISS: Popular communities retrieved from SQL Server.");


            // RETRIEVE COMMUNITIES BY POPULARITY
            var communities = await _dbSet

                .AsNoTracking()

                .OrderByDescending(c => c.Members.Count)

                .ThenBy(c => c.Id)

                .ToListAsync();


            // CACHE EXPIRATION
            var cacheOptions = new MemoryCacheEntryOptions()

                .SetAbsoluteExpiration(
                    TimeSpan.FromMinutes(5));


            // STORE COMMUNITIES IN CACHE
            var communitiesJson =
                JsonSerializer.Serialize(communities);

            _cache.Set(
                PopularCommunitiesCacheKey,
                communitiesJson,
                cacheOptions);


            return communities
                .Take(count)
                .ToList();
        }


        // CHECK COMMUNITY MEMBERSHIP
        public async Task<bool> IsMemberAsync(
            int communityId,
            string userId)
        {
            return await _context.CommunityMembers

                .AnyAsync(m =>

                    m.CommunityId == communityId &&

                    m.UserId == userId);
        }


        // CREATE NEW COMMUNITY
        public override async Task AddAsync(
            Community community)
        {
            await base.AddAsync(community);

            await SaveAsync();


            // INVALIDATE POPULAR COMMUNITIES CACHE
            InvalidateCache();
        }


        // JOIN COMMUNITY
        public async Task AddMemberAsync(
            CommunityMember member)
        {
            await _context.CommunityMembers
                .AddAsync(member);

            await SaveAsync();


            // MEMBERSHIP COUNT HAS CHANGED
            InvalidateCache();
        }


        // LEAVE COMMUNITY
        public async Task RemoveMemberAsync(
            CommunityMember member)
        {
            _context.CommunityMembers.Remove(member);

            await SaveAsync();


            // MEMBERSHIP COUNT HAS CHANGED
            InvalidateCache();
        }


        // GET COMMUNITY MEMBER
        public async Task<CommunityMember?> GetMemberAsync(
            int communityId,
            string userId)
        {
            return await _context.CommunityMembers

                .FirstOrDefaultAsync(m =>

                    m.CommunityId == communityId &&

                    m.UserId == userId);
        }


        // CHECK WHETHER COMMUNITY NAME EXISTS
        public async Task<bool> NameExistsAsync(
            string name)
        {
            return await _dbSet

                .AnyAsync(c => c.Name == name);
        }


        // CLEAR POPULAR COMMUNITIES CACHE
        public void InvalidateCache()
        {
            _cache.Remove(PopularCommunitiesCacheKey);

            _logger.LogInformation(
                "CACHE INVALIDATED: Popular communities cache cleared.");
        }
    }
}
