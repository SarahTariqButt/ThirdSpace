using System.ComponentModel.DataAnnotations;

namespace ThirdSpace.Models
{
    public class AccountAppeal
    {
        public int Id { get; set; }
        [Required] public string UserId { get; set; } = string.Empty;
        public User User { get; set; } = null!;
        [Required, StringLength(160)] public string Subject { get; set; } = string.Empty;
        [Required, StringLength(2000, MinimumLength = 20)] public string Message { get; set; } = string.Empty;
        [Required, StringLength(24)] public string Status { get; set; } = "Pending";
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
        [StringLength(2000)] public string? AdminResponse { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewedByUserId { get; set; }
        public User? ReviewedByUser { get; set; }
    }
}
