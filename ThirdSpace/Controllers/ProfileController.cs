
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using ThirdSpace.Models;
using ThirdSpace.Interfaces;
using ThirdSpace.ViewModels;
using ThirdSpace.Helpers;
using ThirdSpace.Data;
using Microsoft.EntityFrameworkCore;

namespace ThirdSpace.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<User> _userManager;

        private readonly IHomePostRepository
            _homePostRepository;

        private readonly IWebHostEnvironment
            _environment;

        private readonly ApplicationDbContext _context;

        public ProfileController(
            UserManager<User> userManager,
            IHomePostRepository homePostRepository,
            IWebHostEnvironment environment,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _homePostRepository = homePostRepository;
            _environment = environment;
            _context = context;
        }


        // VIEW MY PROFILE
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
                return Challenge();

            var posts = await _context.HomePosts
                .AsNoTracking()
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments).ThenInclude(c => c.User)
                .Where(p => p.UserId == user.Id)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            ViewBag.Posts = posts;

            return View(user);
        }


        // EDIT PROFILE PAGE
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
                return Challenge();

            var model = new EditProfileViewModel
            {
                Name = user.Name ?? user.UserName ?? "",
                Bio = user.Bio,
                ExistingProfilePicture =
                    user.ProfilePicture
            };

            return View(model);
        }


        // SAVE PROFILE CHANGES
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            EditProfileViewModel model)
        {
            var user = await _userManager
                .GetUserAsync(User);

            if (user == null)
                return Challenge();

            model.ExistingProfilePicture =
                user.ProfilePicture;

            if (!ModelState.IsValid)
                return View(model);

            if (string.IsNullOrWhiteSpace(model.Name))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "Please enter your name.");

                return View(model);
            }

            string? picturePath =
                user.ProfilePicture;

            if (model.ProfileImage != null)
            {
                try
                {
                    picturePath = await ImageUploadHelper
                        .SaveImageAsync(
                            model.ProfileImage,
                            _environment,
                            "profiles");
                }
                catch (InvalidDataException ex)
                {
                    ModelState.AddModelError(
                        nameof(model.ProfileImage),
                        ex.Message);

                    return View(model);
                }
            }

            user.Name = model.Name.Trim();

            user.Bio = model.Bio?.Trim();

            user.ProfilePicture = picturePath;

            var result = await _userManager
                .UpdateAsync(user);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            TempData["Success"] =
                "Profile updated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
