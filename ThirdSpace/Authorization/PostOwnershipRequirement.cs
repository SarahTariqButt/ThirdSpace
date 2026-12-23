using Microsoft.AspNetCore.Authorization;

namespace ThirdSpace.Authorization
{
    public class PostOwnershipRequirement : IAuthorizationRequirement
    {
        public PostOwnershipRequirement(string action)
        {
            Action = action;
        }

        public string Action { get; }
    }
}
