
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;
using ThirdSpace.Interfaces;
using ThirdSpace.Models.Marketplace;

namespace ThirdSpace.Repositories
{
    public class ChatRepository : Repository<Chat>, IChatRepository
    {
        public ChatRepository(ApplicationDbContext context)
            : base(context)
        {
        }

        public async Task<List<Chat>> GetUserChatsAsync(string userId)
        {
            return await _dbSet
                .AsNoTracking()
                .Include(c => c.Listing)
                .Include(c => c.Buyer)
                .Include(c => c.Seller)
                .Where(c =>
                    c.BuyerId == userId ||
                    c.SellerId == userId)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        public async Task<Chat?> GetByIdAsync(
            int chatId,
            string userId)
        {
            return await _dbSet
                .AsNoTracking()
                .Include(c => c.Listing)
                .Include(c => c.Buyer)
                .Include(c => c.Seller)
                .FirstOrDefaultAsync(c =>
                    c.Id == chatId &&
                    (c.BuyerId == userId ||
                     c.SellerId == userId));
        }

        public async Task<Chat?> FindChatAsync(
            int listingId,
            string buyerId,
            string sellerId)
        {
            return await _dbSet
                .FirstOrDefaultAsync(c =>
                    c.ListingId == listingId &&
                    c.BuyerId == buyerId &&
                    c.SellerId == sellerId);
        }

        public async Task<Chat> AddChatAsync(Chat chat)
        {
            await base.AddAsync(chat);

            await SaveAsync();

            return chat;
        }

        public async Task<List<ChatMessage>> GetMessagesAsync(
            int chatId)
        {
            return await _context.ChatMessages
                .AsNoTracking()
                .Where(m => m.ChatId == chatId)
                .OrderBy(m => m.SentAt)
                .ThenBy(m => m.Id)
                .ToListAsync();
        }

        public async Task AddMessageAsync(ChatMessage message)
        {
            await _context.ChatMessages.AddAsync(message);

            await SaveAsync();
        }


        // COUNT ALL UNREAD INCOMING MESSAGES
        public async Task<int> GetUnreadMessageCountAsync(
            string userId)
        {
            return await _context.ChatMessages
                .AsNoTracking()
                .CountAsync(m =>
                    !m.IsRead &&
                    m.SenderId != userId &&
                    (m.Chat.BuyerId == userId ||
                     m.Chat.SellerId == userId));
        }


        // MARK INCOMING MESSAGES AS READ
        public async Task MarkMessagesAsReadAsync(
            int chatId,
            string userId)
        {
            await _context.ChatMessages
                .Where(m =>
                    m.ChatId == chatId &&
                    m.SenderId != userId &&
                    !m.IsRead &&
                    (m.Chat.BuyerId == userId ||
                     m.Chat.SellerId == userId))
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        m => m.IsRead,
                        true));
        }
    }
}
