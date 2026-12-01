using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using ThirdSpace.Interfaces;
using ThirdSpace.Models.Communities;

namespace ThirdSpace.ViewComponents
{
    public class JoinedCommunitiesViewComponent : ViewComponent
    {
        private readonly ICommunityRepository _communityRepository;

        public JoinedCommunitiesViewComponent(
            ICommunityRepository communityRepository)
        {
            _communityRepository = communityRepository;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = HttpContext.User
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return View(new List<Community>());
            }

            var communities = await _communityRepository
                .GetJoinedCommunitiesAsync(userId);

            return View(communities);
        }
    }
}