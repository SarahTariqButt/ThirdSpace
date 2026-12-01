using ThirdSpace.Models.Marketplace;

namespace ThirdSpace.Interfaces
{
    public interface IListingRepository : IRepository<Listing>
    {
        new Task<List<Listing>> GetAllAsync();

        Task<List<Listing>> SearchAsync(
            string? query,
            string? category,
            decimal? minPrice,
            decimal? maxPrice);

        Task<List<Listing>> GetBySellerAsync(string sellerId);

        Task UpdateAsync(Listing listing);
    }
}