using ThirdSpace.Models.Communities;

namespace ThirdSpace.Interfaces
{
    public interface ICommunityRepository : IRepository<Community>
    {
        new Task<List<Community>> GetAllAsync();

        Task<List<Community>> GetJoinedCommunitiesAsync(string userId);

        Task<List<Community>> GetPopularCommunitiesAsync(int count = 5);

        Task<bool> IsMemberAsync(int communityId, string userId);

        Task AddMemberAsync(CommunityMember member);

        Task RemoveMemberAsync(CommunityMember member);

        Task<CommunityMember?> GetMemberAsync(int communityId, string userId);

        Task<bool> NameExistsAsync(string name);
    }
}