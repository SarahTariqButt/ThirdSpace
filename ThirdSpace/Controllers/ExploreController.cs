
using Microsoft.AspNetCore.SignalR;
using ThirdSpace.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThirdSpace.Data;
using ThirdSpace.Models;
using ThirdSpace.ViewModels;
using HomePost = ThirdSpace.Models.Home.Post;

namespace ThirdSpace.Controllers
{
    [Authorize]
    public class ExploreController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IHubContext<NotificationHub> _hubContext;

        public ExploreController(
            ApplicationDbContext context,
            UserManager<User> userManager,
            IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        // CHECK AJAX REQUEST
        private bool IsAjax()
        {
            return Request.Headers["X-Requested-With"].ToString()
                   == "XMLHttpRequest";
        }

        // UPDATE NOTIFICATION COUNT
        private async Task UpdateNotificationCount(string userId)
        {
            int count = await _context.FriendRequests
                .CountAsync(r =>
                    r.ReceiverId == userId &&
                    r.Status == "Pending");

            await _hubContext.Clients
                .Group($"User_{userId}")
                .SendAsync("UpdateNotificationCount", count);
        }

        // SEND REAL-TIME RELATIONSHIP UPDATE
        private async Task NotifyRelationship(
            string userId,
            string friendId,
            string status)
        {
            await _hubContext.Clients
                .Group($"User_{userId}")
                .SendAsync("FriendshipUpdated", new
                {
                    friendId = friendId,
                    status = status
                });
        }

        // NOTIFY BOTH USERS
        private async Task NotifyBothUsers(
            string userId,
            string friendId,
            string status)
        {
            await NotifyRelationship(userId, friendId, status);
            await NotifyRelationship(friendId, userId, status);
        }


        // EXPLORE INDEX
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Set<HomePost>()
                .Include(p => p.User)
                .Include(p => p.Likes).ThenInclude(l => l.User)
                .Include(p => p.Comments).ThenInclude(c => c.User)
                .Where(p => p.ImagePath != null || p.Content != null);

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();

                query = query.Where(p =>
                    p.Content.Contains(term));
            }

            var posts = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(posts);
        }


        // DISCOVER PEOPLE
        [HttpGet]
        public async Task<IActionResult> DiscoverPeople()
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var users = await _userManager.Users
                .Where(u => u.Id != userId)
                .OrderBy(u => u.UserName)
                .ToListAsync();

            var requests = await _context.FriendRequests
                .Where(r =>
                    r.SenderId == userId ||
                    r.ReceiverId == userId)
                .ToListAsync();

            ViewBag.FriendRequests = requests;

            return View(users);
        }


        // AJAX: SEND FRIEND REQUEST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendRequest(string receiverId)
        {
            var userId = _userManager.GetUserId(User);

            bool isAjax = IsAjax();

            if (string.IsNullOrWhiteSpace(receiverId) ||
                string.IsNullOrEmpty(userId) ||
                userId == receiverId)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid friend request."
                });
            }

            var receiver = await _userManager.FindByIdAsync(receiverId);

            if (receiver == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "User not found."
                });
            }

            var existingRequest = await _context.FriendRequests
                .FirstOrDefaultAsync(r =>
                    (r.SenderId == userId &&
                     r.ReceiverId == receiverId) ||
                    (r.SenderId == receiverId &&
                     r.ReceiverId == userId));

            if (existingRequest != null)
            {
                if (existingRequest.Status == "Pending" ||
                    existingRequest.Status == "Accepted")
                {
                    return Conflict(new
                    {
                        success = false,
                        message = "A friend request or friendship already exists."
                    });
                }

                // ALLOW A NEW REQUEST AFTER REJECTION
                if (existingRequest.SenderId == userId)
                {
                    existingRequest.Status = "Pending";
                    existingRequest.CreatedAt = DateTime.UtcNow;
                }
                else
                {
                    // Previous request was in the opposite direction.
                    _context.FriendRequests.Remove(existingRequest);

                    await _context.SaveChangesAsync();

                    _context.FriendRequests.Add(new FriendRequest
                    {
                        SenderId = userId,
                        ReceiverId = receiverId,
                        Status = "Pending",
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }
            else
            {
                _context.FriendRequests.Add(new FriendRequest
                {
                    SenderId = userId,
                    ReceiverId = receiverId,
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            // UPDATE RECEIVER'S NOTIFICATION COUNT
            await UpdateNotificationCount(receiverId);

            // UPDATE BOTH USERS' RELATIONSHIP STATES
            await NotifyRelationship(userId, receiverId, "PendingSent");
            await NotifyRelationship(receiverId, userId, "PendingReceived");

            if (isAjax)
            {
                return Json(new
                {
                    success = true,
                    status = "Pending",
                    message = "Friend request sent successfully."
                });
            }

            return RedirectToAction(nameof(DiscoverPeople));
        }


        // AJAX: CANCEL FRIEND REQUEST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelRequest(string receiverId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId) ||
                string.IsNullOrWhiteSpace(receiverId) ||
                userId == receiverId)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request."
                });
            }

            var request = await _context.FriendRequests
                .FirstOrDefaultAsync(r =>
                    r.SenderId == userId &&
                    r.ReceiverId == receiverId &&
                    r.Status == "Pending");

            if (request == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Pending friend request not found."
                });
            }

            _context.FriendRequests.Remove(request);

            await _context.SaveChangesAsync();

            // UPDATE RECEIVER'S NOTIFICATION COUNT
            await UpdateNotificationCount(receiverId);

            // UPDATE BOTH USERS
            await NotifyBothUsers(userId, receiverId, "None");

            if (IsAjax())
            {
                return Json(new
                {
                    success = true,
                    status = "Cancelled",
                    message = "Friend request cancelled successfully."
                });
            }

            return RedirectToAction(nameof(DiscoverPeople));
        }


        // RECEIVED AND SENT FRIEND REQUESTS
        [HttpGet]
        public async Task<IActionResult> FriendRequests()
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var receivedRequests = await _context.FriendRequests
                .AsNoTracking()
                .Include(r => r.Sender)
                .Where(r =>
                    r.ReceiverId == userId &&
                    r.Status == "Pending")
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var sentRequests = await _context.FriendRequests
                .AsNoTracking()
                .Include(r => r.Receiver)
                .Where(r =>
                    r.SenderId == userId &&
                    r.Status == "Pending")
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var viewModel = new FriendRequestsViewModel
            {
                ReceivedRequests = receivedRequests,
                SentRequests = sentRequests
            };

            return View(viewModel);
        }


        // AJAX: ACCEPT FRIEND REQUEST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptRequest(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var request = await _context.FriendRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.ReceiverId == userId &&
                    r.Status == "Pending");

            if (request == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Friend request not found."
                });
            }

            string senderId = request.SenderId;

            request.Status = "Accepted";

            await _context.SaveChangesAsync();

            // UPDATE RECEIVER'S NOTIFICATION COUNT
            await UpdateNotificationCount(userId);

            // BOTH USERS NOW HAVE A FRIENDSHIP
            await NotifyBothUsers(userId, senderId, "Friends");

            if (IsAjax())
            {
                return Json(new
                {
                    success = true,
                    status = "Accepted",
                    message = "Friend request accepted. You are now friends."
                });
            }

            return RedirectToAction(nameof(FriendRequests));
        }


        // AJAX: REJECT FRIEND REQUEST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectRequest(int id)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var request = await _context.FriendRequests
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.ReceiverId == userId &&
                    r.Status == "Pending");

            if (request == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Friend request not found."
                });
            }

            string senderId = request.SenderId;

            request.Status = "Rejected";

            await _context.SaveChangesAsync();

            // UPDATE RECEIVER'S NOTIFICATION COUNT
            await UpdateNotificationCount(userId);

            // UPDATE BOTH USERS' RELATIONSHIP STATES
            await NotifyRelationship(userId, senderId, "None");
            await NotifyRelationship(senderId, userId, "None");

            if (IsAjax())
            {
                return Json(new
                {
                    success = true,
                    status = "Rejected",
                    message = "Friend request rejected."
                });
            }

            return RedirectToAction(nameof(FriendRequests));
        }


        // AJAX: UNFRIEND
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unfriend(string friendId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId) ||
                string.IsNullOrWhiteSpace(friendId) ||
                userId == friendId)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid friendship."
                });
            }

            // FIND ACCEPTED FRIENDSHIP IN EITHER DIRECTION
            var friendship = await _context.FriendRequests
                .FirstOrDefaultAsync(r =>
                    r.Status == "Accepted" &&
                    (
                        (r.SenderId == userId &&
                         r.ReceiverId == friendId)
                        ||
                        (r.SenderId == friendId &&
                         r.ReceiverId == userId)
                    ));

            if (friendship == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Friendship not found."
                });
            }

            _context.FriendRequests.Remove(friendship);

            await _context.SaveChangesAsync();

            // UPDATE BOTH USERS' RELATIONSHIP STATES
            await NotifyBothUsers(userId, friendId, "None");

            if (IsAjax())
            {
                return Json(new
                {
                    success = true,
                    status = "Unfriended",
                    message = "Friendship removed successfully."
                });
            }

            return RedirectToAction(nameof(DiscoverPeople));
        }
    }
}
