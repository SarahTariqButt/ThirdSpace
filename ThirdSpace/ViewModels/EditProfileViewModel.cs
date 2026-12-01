
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ThirdSpace.ViewModels
{
    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "Please enter your name.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string Name { get; set; } = "";

        [StringLength(500)]
        public string? Bio { get; set; }

        [Display(Name = "Profile Picture")]
        public IFormFile? ProfileImage { get; set; }

        public string? ExistingProfilePicture { get; set; }
    }
}
