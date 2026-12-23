
using ThirdSpace.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using ThirdSpace.Data;
using ThirdSpace.Models;
using ThirdSpace.Models.Marketplace;
using ThirdSpace.ViewModels;
using ThirdSpace.Hubs;
using ThirdSpace.Helpers;
using ThirdSpace.Repositories;

namespace ThirdSpace.Controllers
{
    [Authorize]
    public class MarketplaceController : Controller
    {
        private readonly IListingRepository _listingRepository;
        private readonly IMemoryCache _cache;
        private readonly IChatRepository _chatRepository;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _users;
        private readonly IWebHostEnvironment _environment;
        private readonly IHubContext<ChatHub> _chatHubContext;
        private readonly IHubContext<NotificationHub> _notificationHubContext;

        public MarketplaceController(
            ApplicationDbContext context,
            UserManager<User> users,
            IWebHostEnvironment environment,
            IListingRepository listingRepository,
            IMemoryCache cache,
            IChatRepository chatRepository,
            IHubContext<ChatHub> chatHubContext,
            IHubContext<NotificationHub> notificationHubContext)
        {
            _context = context;
            _users = users;
            _environment = environment;
            _listingRepository = listingRepository;
            _cache = cache;
            _chatRepository = chatRepository;
            _chatHubContext = chatHubContext;
            _notificationHubContext = notificationHubContext;
        }

        // BROWSE ALL LISTINGS
        public async Task<IActionResult> Index()
        {
            var listings = await _listingRepository.GetAllAsync();

            return View(listings);
        }

        // SEARCH LISTINGS WITH SESSION AND AJAX
        [HttpGet]
        public async Task<IActionResult> SearchListings(
            string? query,
            string? category,
            decimal? minPrice,
            decimal? maxPrice,
            bool clearFilters = false)
        {
            var userId = _users.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var session = HttpContext.Session;

            await session.LoadAsync();

            var prefix = $"Marketplace.{userId}.";

            bool isAjax = Request.Headers["X-Requested-With"]
                .ToString() == "XMLHttpRequest";

            bool hasFilters =
                Request.Query.ContainsKey("query") ||
                Request.Query.ContainsKey("category") ||
                Request.Query.ContainsKey("minPrice") ||
                Request.Query.ContainsKey("maxPrice");

            // CLEAR SAVED SESSION FILTERS
            if (clearFilters)
            {
                session.Remove(prefix + "Query");
                session.Remove(prefix + "Category");
                session.Remove(prefix + "MinPrice");
                session.Remove(prefix + "MaxPrice");

                query = null;
                category = null;
                minPrice = null;
                maxPrice = null;

                ModelState.Clear();
            }

            // RETRIEVE PREVIOUS FILTERS FROM SESSION
            else if (!hasFilters && !isAjax)
            {
                query = session.GetString(prefix + "Query");
                category = session.GetString(prefix + "Category");

                minPrice = ReadSessionPrice(
                    session.GetString(prefix + "MinPrice"));

                maxPrice = ReadSessionPrice(
                    session.GetString(prefix + "MaxPrice"));
            }

            // PASS FILTERS TO THE VIEW
            ViewBag.Query = query;
            ViewBag.Category = category;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            // VALIDATE PRICE RANGE
            if (!ModelState.IsValid ||
                minPrice < 0 ||
                maxPrice < 0 ||
                (minPrice.HasValue &&
                 maxPrice.HasValue &&
                 minPrice.Value > maxPrice.Value))
            {
                const string errorMessage =
                    "Please enter a valid price range.";

                if (isAjax)
                    return BadRequest(errorMessage);

                ModelState.AddModelError(
                    string.Empty,
                    errorMessage);

                return View(new List<Listing>());
            }

            // EXISTING DAPPER SEARCH
            var listings = await _listingRepository.SearchAsync(
                query,
                category,
                minPrice,
                maxPrice);

            // SAVE FILTERS IN SESSION
            if (!clearFilters && (hasFilters || isAjax))
            {
                session.SetString(prefix + "Query", query ?? "");
                session.SetString(prefix + "Category", category ?? "");

                session.SetString(
                    prefix + "MinPrice",
                    minPrice?.ToString(
                        CultureInfo.InvariantCulture) ?? "");

                session.SetString(
                    prefix + "MaxPrice",
                    maxPrice?.ToString(
                        CultureInfo.InvariantCulture) ?? "");
            }

            // RETURN PARTIAL VIEW FOR AJAX
            if (isAjax)
            {
                return PartialView(
                    "_SearchListingResults",
                    listings);
            }

            return View(listings);
        }

        // CONVERT SESSION PRICE STRING TO DECIMAL
        private static decimal? ReadSessionPrice(string? value)
        {
            return decimal.TryParse(
                value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var price)
                ? price
                : null;
        }

        // LISTING DETAILS
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var listing = await _context.Listings
                .AsNoTracking()
                .Include(l => l.Seller)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (listing == null)
                return NotFound();

            return View(listing);
        }

        // CREATE LISTING PAGE
        [HttpGet]
        public IActionResult CreateListings()
        {
            return View(new MarketplaceListingInput());
        }

        // CREATE LISTING
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateListings(
            MarketplaceListingInput input)
        {
            ValidatePhoto(input.Photo);

            if (!ModelState.IsValid)
                return View(input);

            var listing = new Listing
            {
                Title = input.Title.Trim(),
                Description = input.Description.Trim(),
                Price = input.Price,
                Category = input.Category.Trim(),
                Condition = input.Condition.Trim(),
                Location = input.Location.Trim(),
                InStock = true,
                SellerId = _users.GetUserId(User)!,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                listing.ImagePath = await SavePhoto(input.Photo);
            }
            catch (InvalidDataException ex)
            {
                ModelState.AddModelError(nameof(input.Photo), ex.Message);
                return View(input);
            }

            // Save through repository to invalidate Browse All cache.
            await _listingRepository.AddAsync(listing);

            TempData["Success"] =
                "Listing published successfully.";

            return RedirectToAction(nameof(YourListings));
        }

        // USER'S OWN LISTINGS
        [HttpGet]
        public async Task<IActionResult> YourListings()
        {
            string userId = _users.GetUserId(User)!;

            var listings = await _context.Listings
                .AsNoTracking()
                .Where(l => l.SellerId == userId)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            return View(listings);
        }

        // EDIT LISTING PAGE
        [HttpGet]
        public async Task<IActionResult> EditListing(int id)
        {
            var listing = await OwnedListing(id);

            if (listing == null)
                return NotFound();

            return View(new MarketplaceListingInput
            {
                Id = listing.Id,
                Title = listing.Title,
                Description = listing.Description,
                Price = listing.Price,
                Category = listing.Category,
                Condition = listing.Condition,
                Location = listing.Location,
                InStock = listing.InStock,
                ExistingImagePath = listing.ImagePath
            });
        }

        // UPDATE LISTING
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditListing(
            int id,
            MarketplaceListingInput input)
        {
            if (id != input.Id)
                return BadRequest();

            var listing = await OwnedListing(id);

            if (listing == null)
                return NotFound();

            ValidatePhoto(input.Photo);

            if (!ModelState.IsValid)
            {
                input.ExistingImagePath = listing.ImagePath;
                return View(input);
            }

            listing.Title = input.Title.Trim();
            listing.Description = input.Description.Trim();
            listing.Price = input.Price;
            listing.Category = input.Category.Trim();
            listing.Condition = input.Condition.Trim();
            listing.Location = input.Location.Trim();
            listing.InStock = input.InStock;

            if (input.Photo != null)
            {
                try
                {
                    listing.ImagePath = await SavePhoto(input.Photo);
                }
                catch (InvalidDataException ex)
                {
                    input.ExistingImagePath = listing.ImagePath;
                    ModelState.AddModelError(nameof(input.Photo), ex.Message);
                    return View(input);
                }
            }

            await _context.SaveChangesAsync();

            // Refresh Browse All for every user.
            InvalidateMarketplaceListingsCache();

            TempData["Success"] = "Listing updated.";

            return RedirectToAction(nameof(YourListings));
        }

        // CHANGE LISTING AVAILABILITY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetAvailability(
            int id,
            bool inStock)
        {
            var listing = await OwnedListing(id);

            if (listing == null)
                return NotFound();

            listing.InStock = inStock;

            await _context.SaveChangesAsync();

            // Refresh Browse All when listing availability changes.
            InvalidateMarketplaceListingsCache();

            TempData["Success"] = inStock
                ? "Listing is available again."
                : "Listing marked as sold.";

            return RedirectToAction(nameof(YourListings));
        }

        // DELETE LISTING
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteListing(int id)
        {
            var listing = await OwnedListing(id);

            if (listing == null)
                return NotFound();

            await using var tx =
                await _context.Database.BeginTransactionAsync();

            var chats = await _context.Chats
                .Where(c => c.ListingId == id)
                .ToListAsync();

            var chatIds = chats
                .Select(c => c.Id)
                .ToList();

            var messages = await _context.ChatMessages
                .Where(m => chatIds.Contains(m.ChatId))
                .ToListAsync();

            _context.ChatMessages.RemoveRange(messages);
            _context.Chats.RemoveRange(chats);
            _context.Listings.Remove(listing);

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            // Remove deleted listing from Browse All cache.
            InvalidateMarketplaceListingsCache();

            TempData["Success"] =
                "Listing and its related conversations deleted.";

            return RedirectToAction(nameof(YourListings));
        }

        // DISPLAY USER CHATS
        [HttpGet]
        public async Task<IActionResult> Chats(int? id)
        {
            var userId = _users.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var chats = await _chatRepository
                .GetUserChatsAsync(userId);

            var selected = id.HasValue
                ? chats.FirstOrDefault(c => c.Id == id.Value)
                : chats.FirstOrDefault();

            if (id.HasValue && selected == null)
                return NotFound();

            ViewBag.SelectedChatId = selected?.Id;

            ViewBag.Messages = selected == null
                ? new List<ChatMessage>()
                : await _chatRepository.GetMessagesAsync(selected.Id);

            ViewBag.UserId = userId;

            return View(chats);
        }

        // MARK CHAT MESSAGES AS READ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int chatId)
        {
            var userId = _users.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var chat = await _chatRepository
                .GetByIdAsync(chatId, userId);

            if (chat == null)
                return NotFound();

            await _chatRepository
                .MarkMessagesAsReadAsync(chatId, userId);

            await _notificationHubContext.Clients
                .Group($"User_{userId}")
                .SendAsync("ChatNotificationsChanged");

            return Json(new
            {
                success = true
            });
        }

        // START CHAT WITH SELLER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartChat(int listingId)
        {
            var userId = _users.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var listing = await _context.Listings
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == listingId);

            if (listing == null)
                return NotFound();

            if (listing.SellerId == userId)
                return BadRequest("You cannot message yourself.");

            var chat = await _context.Chats
                .FirstOrDefaultAsync(c =>
                    c.ListingId == listingId &&
                    c.BuyerId == userId &&
                    c.SellerId == listing.SellerId);

            if (chat == null)
            {
                chat = new Chat
                {
                    ListingId = listingId,
                    BuyerId = userId,
                    SellerId = listing.SellerId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Chats.Add(chat);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                nameof(Chats),
                new { id = chat.Id });
        }

        // AJAX AND SIGNALR: SEND CHAT MESSAGE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(
            int chatId,
            string? content)
        {
            var userId = _users.GetUserId(User);

            bool isAjax =
                Request.Headers["X-Requested-With"]
                    .ToString() == "XMLHttpRequest";

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            // VERIFY CONVERSATION MEMBERSHIP
            var chat = await _chatRepository
                .GetByIdAsync(chatId, userId);

            if (chat == null)
            {
                if (isAjax)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Conversation not found."
                    });
                }

                return NotFound();
            }

            // VALIDATE MESSAGE
            if (string.IsNullOrWhiteSpace(content) ||
                content.Trim().Length > 2000)
            {
                const string errorMessage =
                    "Message must contain 1–2000 characters.";

                if (isAjax)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = errorMessage
                    });
                }

                TempData["Error"] = errorMessage;

                return RedirectToAction(
                    nameof(Chats),
                    new { id = chatId });
            }

            // CREATE MESSAGE
            var message = new ChatMessage
            {
                ChatId = chatId,
                SenderId = userId,
                Content = content.Trim(),
                SentAt = DateTime.UtcNow
            };

            // SAVE MESSAGE IN SQL SERVER
            await _chatRepository.AddMessageAsync(message);

            // IDENTIFY MESSAGE RECIPIENT
            var recipientId = chat.BuyerId == userId
                ? chat.SellerId
                : chat.BuyerId;

            // SEND REAL-TIME NOTIFICATION
            await _notificationHubContext.Clients
                .Group($"User_{recipientId}")
                .SendAsync("ChatNotificationsChanged");

            // PREPARE MESSAGE DATA FOR SIGNALR
            var messageData = new
            {
                id = message.Id,
                chatId = message.ChatId,
                senderId = message.SenderId,
                content = message.Content,
                sentAt = message.SentAt
            };

            // SIGNALR: SEND MESSAGE TO BUYER AND SELLER
            await _chatHubContext.Clients
                .Users(new[]
                {
                    chat.BuyerId,
                    chat.SellerId
                })
                .SendAsync(
                    "ReceiveMessage",
                    messageData);

            // RETURN JSON FOR AJAX
            if (isAjax)
            {
                return Json(new
                {
                    success = true,
                    message = messageData
                });
            }

            // NORMAL FORM SUBMISSION FALLBACK
            return RedirectToAction(
                nameof(Chats),
                new { id = chatId });
        }

        // INVALIDATE THE SHARED BROWSE ALL LISTINGS CACHE
        private void InvalidateMarketplaceListingsCache()
        {
            _cache.Remove(ListingRepository.ListingsCacheKey);
        }

        // VERIFY LISTING OWNERSHIP
        private Task<Listing?> OwnedListing(int id)
        {
            var userId = _users.GetUserId(User)!;

            return _context.Listings
                .FirstOrDefaultAsync(l =>
                    l.Id == id &&
                    l.SellerId == userId);
        }

        // VALIDATE UPLOADED IMAGE
        private void ValidatePhoto(IFormFile? photo)
        {
            if (photo == null)
                return;

            if (photo.Length == 0 ||
                photo.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(
                    nameof(MarketplaceListingInput.Photo),
                    "Image must be 1 byte to 5 MB.");
            }

            var extension = Path
                .GetExtension(photo.FileName)
                .ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png" &&
                extension != ".webp")
            {
                ModelState.AddModelError(
                    nameof(MarketplaceListingInput.Photo),
                    "Use JPG, PNG, or WEBP images.");
            }

            if (photo.ContentType != "image/jpeg" &&
                photo.ContentType != "image/png" &&
                photo.ContentType != "image/webp")
            {
                ModelState.AddModelError(
                    nameof(MarketplaceListingInput.Photo),
                    "Invalid image content type.");
            }
        }

        // SAVE UPLOADED IMAGE
        private async Task<string?> SavePhoto(IFormFile? photo)
        {
            if (photo == null)
                return null;

            return await ImageUploadHelper.SaveImageAsync(
                photo,
                _environment,
                "marketplace");
        }
    }
}
