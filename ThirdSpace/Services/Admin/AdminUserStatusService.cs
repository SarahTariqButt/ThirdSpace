using Microsoft.AspNetCore.Identity;
using ThirdSpace.Models;
using ThirdSpace.Services.Caching;

namespace ThirdSpace.Services.Admin
{
    public class AdminUserStatusService : IAdminUserStatusService
    {
        private readonly UserManager<User> _userManager;
        private readonly IAdminCacheInvalidator _cacheInvalidator;
        private readonly ILogger<AdminUserStatusService> _logger;

        public AdminUserStatusService(
            UserManager<User> userManager,
            IAdminCacheInvalidator cacheInvalidator,
            ILogger<AdminUserStatusService> logger)
        {
            _userManager = userManager;
            _cacheInvalidator = cacheInvalidator;
            _logger = logger;
        }

        public async Task<(bool Success, string Message)> SuspendAsync(
            string targetUserId,
            string adminUserId)
        {
            if (string.Equals(targetUserId, adminUserId, StringComparison.Ordinal))
                return (false, "You cannot suspend your own Admin account.");

            var user = await _userManager.FindByIdAsync(targetUserId);
            if (user == null)
                return (false, "User not found.");

            if (user.IsSuspended)
                return (true, $"'{user.UserName}' is already suspended.");

            // Never suspend the last remaining active Administrator.
            var isAdmin = await _userManager.IsInRoleAsync(
                user,
                AdminRoleManager.AdminRole);

            if (isAdmin)
            {
                var activeAdmins = (await _userManager
                    .GetUsersInRoleAsync(AdminRoleManager.AdminRole))
                    .Count(u => !u.IsSuspended);

                if (activeAdmins <= 1)
                    return (false, "The last active Admin account cannot be suspended.");
            }

            user.IsSuspended = true;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "Unable to suspend user {UserId}: {Errors}",
                    targetUserId,
                    string.Join("; ", result.Errors.Select(e => e.Description)));

                return (false, "Unable to suspend this account.");
            }

            _cacheInvalidator.InvalidateStatistics();

            return (true, $"'{user.UserName}' has been suspended.");
        }

        public async Task<(bool Success, string Message)> RestoreAsync(
            string targetUserId)
        {
            var user = await _userManager.FindByIdAsync(targetUserId);
            if (user == null)
                return (false, "User not found.");

            if (!user.IsSuspended)
                return (true, $"'{user.UserName}' is already active.");

            user.IsSuspended = false;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "Unable to restore user {UserId}: {Errors}",
                    targetUserId,
                    string.Join("; ", result.Errors.Select(e => e.Description)));

                return (false, "Unable to restore this account.");
            }

            _cacheInvalidator.InvalidateStatistics();

            return (true, $"'{user.UserName}' has been restored.");
        }
    }
}
