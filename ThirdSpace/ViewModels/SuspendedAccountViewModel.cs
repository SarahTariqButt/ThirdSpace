using System.ComponentModel.DataAnnotations;

namespace ThirdSpace.ViewModels
{
    public class SuspendedAccountViewModel
    {
        public string Email { get; set; } = string.Empty;
        public string AppealToken { get; set; } = string.Empty;
        [Required, StringLength(160, MinimumLength = 5)]
        public string Subject { get; set; } = "Request to review my suspended account";
        [Required, StringLength(2000, MinimumLength = 20)]
        public string Message { get; set; } = string.Empty;
        public string? SuspensionReason { get; set; }
        public DateTime? SuspendedAt { get; set; }
        public string? StatusMessage { get; set; }
        public string? AppealStatus { get; set; }
        public string? AppealResponse { get; set; }
        public DateTime? AppealSubmittedAt { get; set; }
    }
}
