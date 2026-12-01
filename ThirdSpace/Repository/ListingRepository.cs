
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;
using ThirdSpace.Data;
using ThirdSpace.Interfaces;
using ThirdSpace.Models.Marketplace;

namespace ThirdSpace.Repositories
{
    public class ListingRepository
        : Repository<Listing>, IListingRepository
    {
        private readonly IMemoryCache _cache;

        private readonly ILogger<ListingRepository> _logger;

        public const string ListingsCacheKey =
            "Marketplace_AvailableListings";


        // DEPENDENCY INJECTION
        public ListingRepository(
            ApplicationDbContext context,
            IMemoryCache cache,
            ILogger<ListingRepository> logger)
            : base(context)
        {
            _cache = cache;

            _logger = logger;
        }


        // DAPPER + IN-MEMORY CACHE
        // GET AVAILABLE LISTINGS
        public new async Task<List<Listing>> GetAllAsync()
        {
            // CHECK WHETHER DATA EXISTS IN CACHE
            if (_cache.TryGetValue<string>(
                ListingsCacheKey,
                out var cachedJson) &&
                cachedJson != null)
            {
                _logger.LogInformation(
                    "CACHE HIT: Marketplace listings retrieved from memory.");

                var cachedListings =
                    JsonSerializer.Deserialize<List<Listing>>(
                        cachedJson);

                if (cachedListings != null)
                {
                    await LoadSellersAsync(cachedListings);

                    return cachedListings;
                }
            }


            // CACHE MISS: RETRIEVE FROM DATABASE
            _logger.LogInformation(
                "CACHE MISS: Marketplace listings retrieved from SQL Server.");

            var connection =
                _context.Database.GetDbConnection();

            string sql = @"
                SELECT *
                FROM [Listings]
                WHERE [InStock] = 1
                ORDER BY [CreatedAt] DESC";


            var listings = (await connection
                .QueryAsync<Listing>(sql))
                .ToList();


            // CACHE CONFIGURATION
            var cacheOptions = new MemoryCacheEntryOptions()

                .SetAbsoluteExpiration(
                    TimeSpan.FromMinutes(5));


            // STORE LISTING DATA IN MEMORY
            // BEFORE LOADING USER NAVIGATION PROPERTIES
            var listingsJson =
                JsonSerializer.Serialize(listings);

            _cache.Set(
                ListingsCacheKey,
                listingsJson,
                cacheOptions);


            // LOAD SELLER INFORMATION
            await LoadSellersAsync(listings);

            return listings;
        }


        // GENERIC REPOSITORY IMPLEMENTATION
        async Task<IEnumerable<Listing>>
            IRepository<Listing>.GetAllAsync()
        {
            return await GetAllAsync();
        }


        // DAPPER: SEARCH LISTINGS
        // SEARCH RESULTS ARE RETRIEVED FRESH
        public async Task<List<Listing>> SearchAsync(
            string? query,
            string? category,
            decimal? minPrice,
            decimal? maxPrice)
        {
            var connection =
                _context.Database.GetDbConnection();

            string sql = @"
                SELECT *
                FROM [Listings]
                WHERE [InStock] = 1
                  AND (
                      @Query IS NULL
                      OR [Title] LIKE @SearchPattern
                      OR [Description] LIKE @SearchPattern
                      OR [Location] LIKE @SearchPattern
                  )
                  AND (
                      @Category IS NULL
                      OR [Category] = @Category
                  )
                  AND (
                      @MinPrice IS NULL
                      OR [Price] >= @MinPrice
                  )
                  AND (
                      @MaxPrice IS NULL
                      OR [Price] <= @MaxPrice
                  )
                ORDER BY [CreatedAt] DESC";


            var searchTerm =
                string.IsNullOrWhiteSpace(query)
                    ? null
                    : query.Trim();


            var selectedCategory =
                string.IsNullOrWhiteSpace(category)
                    ? null
                    : category.Trim();


            string? searchPattern =
                searchTerm == null
                    ? null
                    : "%" + searchTerm
                        .Replace("[", "[[]")
                        .Replace("%", "[%]")
                        .Replace("_", "[_]") + "%";


            var parameters = new
            {
                Query = searchTerm,

                SearchPattern = searchPattern,

                Category = selectedCategory,

                MinPrice = minPrice,

                MaxPrice = maxPrice
            };


            var listings = (await connection
                .QueryAsync<Listing>(sql, parameters))
                .ToList();


            await LoadSellersAsync(listings);

            return listings;
        }


        // LOAD SELLER INFORMATION
        private async Task LoadSellersAsync(
            List<Listing> listings)
        {
            var sellerIds = listings

                .Select(l => l.SellerId)

                .Distinct()

                .ToList();


            if (sellerIds.Count == 0)
                return;


            var sellers = await _context.Users

                .AsNoTracking()

                .Where(u => sellerIds.Contains(u.Id))

                .ToDictionaryAsync(u => u.Id);


            foreach (var listing in listings)
            {
                if (sellers.TryGetValue(
                    listing.SellerId,
                    out var seller))
                {
                    listing.Seller = seller;
                }
            }
        }


        // GET LISTINGS BY SELLER
        public async Task<List<Listing>> GetBySellerAsync(
            string sellerId)
        {
            return await _dbSet

                .Where(l => l.SellerId == sellerId)

                .OrderByDescending(l => l.CreatedAt)

                .ToListAsync();
        }


        // GET LISTING BY ID
        public override async Task<Listing?> GetByIdAsync(
            int id)
        {
            return await _dbSet

                .Include(l => l.Seller)

                .FirstOrDefaultAsync(l => l.Id == id);
        }


        // ADD NEW LISTING
        public override async Task AddAsync(
            Listing listing)
        {
            await base.AddAsync(listing);

            await SaveAsync();


            // INVALIDATE CACHE AFTER DATABASE UPDATE
            InvalidateCache();
        }


        // UPDATE EXISTING LISTING
        public async Task UpdateAsync(
            Listing listing)
        {
            base.Update(listing);

            await SaveAsync();


            // INVALIDATE CACHE AFTER DATABASE UPDATE
            InvalidateCache();
        }


        // CLEAR MARKETPLACE CACHE
        public void InvalidateCache()
        {
            _cache.Remove(ListingsCacheKey);

            _logger.LogInformation(
                "CACHE INVALIDATED: Marketplace listings cache cleared.");
        }
    }
}
