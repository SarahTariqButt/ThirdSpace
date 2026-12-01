using ThirdSpace.Models;

namespace ThirdSpace.ViewModels
{
    public class FriendRequestsViewModel
    {
        public List<FriendRequest> ReceivedRequests { get; set; }
            = new List<FriendRequest>();

        public List<FriendRequest> SentRequests { get; set; }
            = new List<FriendRequest>();
    }
}