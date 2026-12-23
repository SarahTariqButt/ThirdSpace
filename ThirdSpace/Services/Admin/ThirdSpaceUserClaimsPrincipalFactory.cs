using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ThirdSpace.Models;

namespace ThirdSpace.Services.Admin
{
    /// <summary>
    /// Adds the current account status and display name to the Identity
    /// principal. Suspension is always re-verified against the database on
    /// every request by cookie validation, so claims cannot become stale.
    /// </summary>
    public class ThirdSpaceUserClaimsPrincipalFactory
        : UserClaimsPrincipalFactory<User>
    {
        public ThirdSpaceUserClaimsPrincipalFactory(
            UserManager<User> userManager,
            IOptions<IdentityOptions> optionsAccessor)
            : base(userManager, optionsAccessor)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
        {
            var identity = await base.GenerateClaimsAsync(user);

            if (!string.IsNullOrWhiteSpace(user.Name))
            {
                identity.AddClaim(new Claim("display_name", user.Name));
            }

            identity.AddClaim(new Claim(
                "is_suspended",
                user.IsSuspended.ToString().ToLowerInvariant()));

            return identity;
        }
    }
}
