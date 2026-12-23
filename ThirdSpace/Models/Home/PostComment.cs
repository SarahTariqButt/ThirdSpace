
using System.ComponentModel.DataAnnotations;
using ThirdSpace.Models;

namespace ThirdSpace.Models.Home
{
    public class PostComment
    {
        public int Id { get; set; }

        public int? HomePostId { get; set; }
        public Post? HomePost { get; set; }

        public int? CommunityPostId { get; set; }
        public ThirdSpace.Models.Communities.Post? CommunityPost { get; set; }

        public string UserId { get; set; } = string.Empty;
        public User User { get; set; } = null!;

        [Required]
        [StringLength(1000)]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
