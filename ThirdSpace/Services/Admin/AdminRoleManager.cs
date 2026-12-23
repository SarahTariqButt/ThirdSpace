using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ThirdSpace.Models;

namespace ThirdSpace.Services.Admin
{
    /// <summary>
    /// Role bootstrap and manual (out-of-band) Admin assignment.
    /// No HTTP endpoint can call these methods; assignment happens only
    /// via the local CLI switch in Program.cs.
    /// </summary>
    public static class AdminRoleManager
    {
        public const string UserRole = "User";
        public const string AdminRole = "Admin";

        public static async Task EnsureRolesAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var roleName in new[] { UserRole, AdminRole })
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
        }

        public static async Task<(bool Success, string Message)> AssignAdminByEmailAsync(
            IServiceProvider services,
            string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return (false, "An email address is required.");

            var userManager = services.GetRequiredService<UserManager<User>>();

            var user = await userManager.FindByEmailAsync(email.Trim());
            if (user == null)
                return (false, $"No registered account found for '{email.Trim()}'.");

            await EnsureRolesAsync(services);

            if (await userManager.IsInRoleAsync(user, AdminRole))
                return (true, $"'{user.Email}' already has the Admin role.");

            var result = await userManager.AddToRoleAsync(user, AdminRole);
            if (!result.Succeeded)
                return (false, string.Join("; ", result.Errors.Select(e => e.Description)));

            // Never alter password, email or any other profile field.
            return (true, $"Admin role assigned to '{user.Email}' ({user.UserName}).");
        }

        public static async Task<int> GetActiveAdminCountAsync(IServiceProvider services)
        {
            var userManager = services.GetRequiredService<UserManager<User>>();

            var admins = await userManager.GetUsersInRoleAsync(AdminRole);
            return admins.Count(u => !u.IsSuspended);
        }
    }
}
