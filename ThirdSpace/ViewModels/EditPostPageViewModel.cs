using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ThirdSpace.ViewModels;

public class EditPostPageViewModel
{
    public int PostId { get; set; }

    [Required]
    public string PostType { get; set; } = "home";

    [StringLength(5000)]
    public string? Content { get; set; }

    [StringLength(200)]
    public string? Title { get; set; }

    [StringLength(10000)]
    public string? Body { get; set; }

    public IFormFile? ReplacementImage { get; set; }
    public bool RemoveImage { get; set; }
    public string? ReturnUrl { get; set; }

    [BindNever]
    public string? ExistingImagePath { get; set; }

    [BindNever]
    public string? AuthorName { get; set; }

    [BindNever]
    public string? AuthorAvatar { get; set; }

    [BindNever]
    public string? CommunityName { get; set; }
}
