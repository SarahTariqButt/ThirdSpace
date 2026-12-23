using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ThirdSpace.ViewModels;

public class EditCommentPageViewModel
{
    public int CommentId { get; set; }

    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }

    [BindNever]
    public string? AuthorName { get; set; }

    [BindNever]
    public string? AuthorAvatar { get; set; }
}
