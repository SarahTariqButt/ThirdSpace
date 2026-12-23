
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json;
using ThirdSpace.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using ThirdSpace.ViewModels;
using ThirdSpace.Models;

namespace ThirdSpace.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IMemoryCache _cache;
        private readonly ApplicationDbContext _db;
        private readonly ITimeLimitedDataProtector _appealProtector;

        public AccountController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IMemoryCache cache, ApplicationDbContext db, IDataProtectionProvider dataProtectionProvider)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _cache = cache;
            _db = db;
            _appealProtector = dataProtectionProvider.CreateProtector("ThirdSpace.SuspensionAppeal.v1").ToTimeLimitedDataProtector();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string username,
            string email,
            string password,
            string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "All fields are required.");

                return View();
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Passwords do not match.");

                return View();
            }

            var user = new User
            {
                UserName = username.Trim(),
                Email = email.Trim()
            };

            var result = await _userManager.CreateAsync(
                user, password);

            if (result.Succeeded)
            {
                _cache.Remove("ThirdSpace.Admin.DashboardStats");
                // Every public registration receives only the existing User role.
                if (!await _userManager.IsInRoleAsync(user, "User"))
                    await _userManager.AddToRoleAsync(user, "User");

                if (_userManager.Options.SignIn.RequireConfirmedAccount)
                {
                    TempData["Success"] =
                        "Account created. Please confirm your email before logging in.";

                    return RedirectToAction("Login");
                }

                await _signInManager.SignInAsync(
                    user,
                    isPersistent: false);

                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View();
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email,
            string password,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Email and password are required.");

                return View();
            }

            var user = await _userManager.FindByEmailAsync(
                email.Trim());




            if (user == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password.");

                return View();
            }

            if (user.IsSuspended)
            {
                // Validate the password and preserve Identity lockout behavior without
                // creating an authenticated cookie for a suspended account.
                var passwordCheck = await _signInManager.CheckPasswordSignInAsync(
                    user, password, lockoutOnFailure: true);
                if (!passwordCheck.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, passwordCheck.IsLockedOut
                        ? "Your account is temporarily locked. Please try again later."
                        : "Invalid email or password.");
                    return View();
                }

                var appealAuthorization = new AppealAuthorizationPayload(
                    user.Id,
                    user.SecurityStamp ?? string.Empty,
                    user.SuspendedAt?.Ticks ?? 0);
                var tokenBytes = _appealProtector.Protect(
                    Encoding.UTF8.GetBytes(JsonSerializer.Serialize(appealAuthorization)),
                    TimeSpan.FromMinutes(30));
                var latestAppeal = await _db.AccountAppeals.AsNoTracking()
                    .Where(a => a.UserId == user.Id)
                    .OrderByDescending(a => a.SubmittedAt)
                    .FirstOrDefaultAsync();

                return View("Suspended", new SuspendedAccountViewModel
                {
                    Email = user.Email ?? email.Trim(),
                    AppealToken = WebEncoders.Base64UrlEncode(tokenBytes),
                    SuspensionReason = user.SuspensionReason,
                    SuspendedAt = user.SuspendedAt,
                    AppealStatus = latestAppeal?.Status,
                    AppealResponse = latestAppeal?.AdminResponse,
                    AppealSubmittedAt = latestAppeal?.SubmittedAt
                });
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                password,
                isPersistent: false,
                lockoutOnFailure: true);


            if (result.Succeeded)
            {
                if (await _userManager.IsInRoleAsync(user, "Admin"))
                    return RedirectToAction("Dashboard", "Admin", new { area = "Admin" });

                if (Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account is temporarily locked. Please try again later.");
            }
            else if (result.RequiresTwoFactor)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Two-factor authentication is required.");
            }
            else if (result.IsNotAllowed)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Sign-in is not allowed. Please check your account confirmation status.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password.");
            }

            return View();
        }


        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitSuspensionAppeal(SuspendedAccountViewModel model)
        {
            AppealAuthorizationPayload authorization;
            try
            {
                var protectedBytes = WebEncoders.Base64UrlDecode(model.AppealToken ?? string.Empty);
                var payloadBytes = _appealProtector.Unprotect(protectedBytes, out _);
                authorization = JsonSerializer.Deserialize<AppealAuthorizationPayload>(payloadBytes)
                    ?? throw new CryptographicException("The appeal authorization payload is invalid.");
            }
            catch (Exception ex) when (ex is CryptographicException || ex is FormatException || ex is ArgumentException || ex is JsonException)
            {
                return BadRequest("This appeal form has expired. Please sign in again to request a review.");
            }

            var user = await _userManager.FindByIdAsync(authorization.UserId);
            if (user == null || !user.IsSuspended ||
                !string.Equals(user.SecurityStamp ?? string.Empty, authorization.SecurityStamp, StringComparison.Ordinal) ||
                (user.SuspendedAt?.Ticks ?? 0) != authorization.SuspendedAtTicks)
            {
                return BadRequest("This appeal authorization is no longer valid. Please sign in again to request a review.");
            }

            if (!ModelState.IsValid)
            {
                model.Email = user.Email ?? string.Empty;
                model.SuspensionReason = user.SuspensionReason;
                model.SuspendedAt = user.SuspendedAt;
                return View("Suspended", model);
            }

            var existingPending = await _db.AccountAppeals.AnyAsync(a => a.UserId == user.Id && a.Status == "Pending");
            if (existingPending)
            {
                return View("AppealSubmitted", new AppealSubmittedViewModel
                {
                    Email = user.Email ?? string.Empty,
                    Message = "You already have an appeal awaiting review. You do not need to submit another one."
                });
            }

            var cleanSubject = (model.Subject ?? string.Empty).Trim();
            var cleanMessage = (model.Message ?? string.Empty).Trim();
            if (cleanSubject.Length < 5 || cleanSubject.Length > 160 || cleanMessage.Length < 20 || cleanMessage.Length > 2000)
            {
                ModelState.AddModelError(nameof(model.Subject), "Enter a subject between 5 and 160 characters.");
                ModelState.AddModelError(nameof(model.Message), "Your explanation must be between 20 and 2,000 characters.");
                model.Email = user.Email ?? string.Empty;
                model.SuspensionReason = user.SuspensionReason;
                model.SuspendedAt = user.SuspendedAt;
                return View("Suspended", model);
            }

            var appeal = new AccountAppeal
            {
                UserId = user.Id,
                Subject = cleanSubject,
                Message = cleanMessage,
                Status = "Pending",
                SubmittedAt = DateTime.UtcNow
            };
            _db.AccountAppeals.Add(appeal);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                // The filtered unique index protects against simultaneous submissions.
                return View("AppealSubmitted", new AppealSubmittedViewModel
                {
                    Email = user.Email ?? string.Empty,
                    Message = "An appeal is already awaiting review for this account."
                });
            }

            return View("AppealSubmitted", new AppealSubmittedViewModel
            {
                Email = user.Email ?? string.Empty,
                Message = "Your appeal has been submitted. The administration team will review it. Your account remains suspended while the appeal is pending."
            });
        }

        private sealed record AppealAuthorizationPayload(
            string UserId,
            string SecurityStamp,
            long SuspendedAtTicks);

        private static bool IsUniqueConstraintViolation(DbUpdateException exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                if (current is SqlException sqlException &&
                    (sqlException.Number == 2601 || sqlException.Number == 2627))
                {
                    return true;
                }
            }

            return false;
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            // Clear all temporary session data
            HttpContext.Session.Clear();

            // Sign out the current user
            await _signInManager.SignOutAsync();

            return RedirectToAction("Login", "Account");
        }
    }
}
