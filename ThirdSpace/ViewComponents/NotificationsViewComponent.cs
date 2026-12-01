
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ThirdSpace.Data;
using ThirdSpace.Interfaces;
using ThirdSpace.ViewModels;

namespace ThirdSpace.ViewComponents
{
    public class NotificationsViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;
        private readonly IChatRepository _chatRepository;

        public NotificationsViewComponent(
            ApplicationDbContext context,
            IChatRepository chatRepository)
        {
            _context = context;
            _chatRepository = chatRepository;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = HttpContext.User
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return View(new NotificationViewModel());
            }

            var friendRequestCount =
                await _context.FriendRequests.CountAsync(r =>
                    r.ReceiverId == userId &&
                    r.Status == "Pending");

            var unreadMessageCount =
                await _chatRepository
                    .GetUnreadMessageCountAsync(userId);

            var model = new NotificationViewModel
            {
                FriendRequestCount = friendRequestCount,
                UnreadMessageCount = unreadMessageCount
            };

            return View(model);
        }
    }
}
