using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;
using ThirdSpace.Interfaces;
using ThirdSpace.Models.Home;

namespace ThirdSpace.Repositories
{
    public class HomePostRepository : Repository<Post>, IHomePostRepository
    {
        public HomePostRepository(ApplicationDbContext context)
            : base(context)
        {
        }

        public new async Task<List<Post>> GetAllAsync()
        {
            return await _dbSet
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments)
                    .ThenInclude(c => c.User)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        async Task<IEnumerable<Post>> IRepository<Post>.GetAllAsync()
        {
            return await GetAllAsync();
        }

        public async Task<List<Post>> GetByUserAsync(string userId)
        {
            return await _dbSet
                .Include(p => p.User)
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public override async Task<Post?> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public override async Task AddAsync(Post post)
        {
            await base.AddAsync(post);
            await SaveAsync();
        }

        public async Task UpdateAsync(Post post)
        {
            base.Update(post);
            await SaveAsync();
        }

        public async Task DeleteAsync(Post post)
        {
            base.Delete(post);
            await SaveAsync();
        }
    }
}