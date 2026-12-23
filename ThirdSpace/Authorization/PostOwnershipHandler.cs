using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using ThirdSpace.Models.Communities;
using CommunityPost = ThirdSpace.Models.Communities.Post;
using HomePost = ThirdSpace.Models.Home.Post;

namespace ThirdSpace.Authorization
{
    /// <summary>
    /// Resource-based authorization for editing or deleting a post.
    /// The owner is always derived from the authenticated ClaimsPrincipal.
    /// </summary>
    public class PostOwnershipHandler
        : AuthorizationHandler<PostOwnershipRequirement>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PostOwnershipRequirement requirement)
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId) ||
                context.User.FindFirstValue("is_suspended") == "true")
            {
                return Task.CompletedTask;
            }

            var ownerId = context.Resource switch
            {
                HomePost homePost => homePost.UserId,
                CommunityPost communityPost => communityPost.UserId,
                _ => null
            };

            if (ownerId != null &&
                string.Equals(ownerId, userId, StringComparison.Ordinal))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
