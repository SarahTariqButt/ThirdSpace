
using ThirdSpace.Models;

namespace ThirdSpace.Models.Home
{
    public class PostLike
    {
        public int Id { get; set; }

        public int? HomePostId { get; set; }
        public Post? HomePost { get; set; }

        public int? CommunityPostId { get; set; }
        public ThirdSpace.Models.Communities.Post? CommunityPost { get; set; }

        public string UserId { get; set; } = string.Empty;
        public User User { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
