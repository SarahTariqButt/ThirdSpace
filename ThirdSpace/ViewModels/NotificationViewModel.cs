namespace ThirdSpace.ViewModels
{
    public class NotificationViewModel
    {
        public int FriendRequestCount { get; set; }

        public int UnreadMessageCount { get; set; }

        public int TotalCount =>
            FriendRequestCount + UnreadMessageCount;
    }
}