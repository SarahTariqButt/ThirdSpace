
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;
using ThirdSpace.Interfaces;

namespace ThirdSpace.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        private readonly ApplicationDbContext _context;
        private readonly IChatRepository _chatRepository;

        public NotificationHub(
            ApplicationDbContext context,
            IChatRepository chatRepository)
        {
            _context = context;
            _chatRepository = chatRepository;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;

            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.AddToGroupAsync(
                    Context.ConnectionId,
                    $"User_{userId}");
            }

            await base.OnConnectedAsync();
        }

        public async Task<object> GetNotificationCounts()
        {
            var userId = Context.UserIdentifier;

            if (string.IsNullOrEmpty(userId))
            {
                throw new HubException("Unauthorized user.");
            }

            var friendRequestCount =
                await _context.FriendRequests.CountAsync(r =>
                    r.ReceiverId == userId &&
                    r.Status == "Pending");

            var unreadMessageCount =
                await _chatRepository
                    .GetUnreadMessageCountAsync(userId);

            return new
            {
                friendRequestCount,
                unreadMessageCount
            };
        }

        public override async Task OnDisconnectedAsync(
            Exception? exception)
        {
            await base.OnDisconnectedAsync(exception);
        }
    }
}
