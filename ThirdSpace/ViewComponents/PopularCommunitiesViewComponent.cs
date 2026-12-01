using Microsoft.AspNetCore.Mvc;
using ThirdSpace.Interfaces;

namespace ThirdSpace.ViewComponents
{
    public class PopularCommunitiesViewComponent : ViewComponent
    {
        private readonly ICommunityRepository _communityRepository;

        public PopularCommunitiesViewComponent(
            ICommunityRepository communityRepository)
        {
            _communityRepository = communityRepository;
        }

        public async Task<IViewComponentResult> InvokeAsync(int count = 5)
        {
            var communities = await _communityRepository
                .GetPopularCommunitiesAsync(count);

            return View(communities);
        }
    }
}