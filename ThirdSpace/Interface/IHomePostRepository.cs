using ThirdSpace.Models.Home;

namespace ThirdSpace.Interfaces
{
    public interface IHomePostRepository : IRepository<Post>
    {
        new Task<List<Post>> GetAllAsync();

        Task<List<Post>> GetByUserAsync(string userId);

        Task UpdateAsync(Post post);

        Task DeleteAsync(Post post);
    }
}