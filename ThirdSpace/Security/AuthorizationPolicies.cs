using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace ThirdSpace.Security;

public sealed class PostOwnerRequirement : IAuthorizationRequirement { }

public sealed record PostOwnershipResource(string OwnerUserId);

public sealed class PostOwnerAuthorizationHandler : AuthorizationHandler<PostOwnerRequirement, PostOwnershipResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PostOwnerRequirement requirement,
        PostOwnershipResource resource)
    {
        var currentUserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(currentUserId) &&
            string.Equals(currentUserId, resource.OwnerUserId, StringComparison.Ordinal))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}

public static class AuthorizationPolicies
{
    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy("AdminOnly", policy => policy
            .RequireAuthenticatedUser()
            .RequireRole("Admin")
            .RequireClaim(ClaimTypes.NameIdentifier));

        options.AddPolicy("AuthenticatedUser", policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim(ClaimTypes.NameIdentifier));

        // These are resource-based policies. Call AuthorizeAsync(User,
        // new PostOwnershipResource(post.UserId), "CanEditOwnPost") before
        // allowing a post owner to edit or delete the resource.
        options.AddPolicy("CanEditOwnPost", policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim(ClaimTypes.NameIdentifier)
            .AddRequirements(new PostOwnerRequirement()));

        options.AddPolicy("CanDeleteOwnPost", policy => policy
            .RequireAuthenticatedUser()
            .RequireClaim(ClaimTypes.NameIdentifier)
            .AddRequirements(new PostOwnerRequirement()));
    }
}
