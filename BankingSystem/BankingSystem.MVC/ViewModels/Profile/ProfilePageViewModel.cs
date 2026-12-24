using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BankingSystem.MVC.ViewModels.Profile
{
    public class ProfilePageViewModel
    {
        [BindNever, ValidateNever]
        public string Email { get; set; } = string.Empty;

        [BindNever, ValidateNever]
        public bool EmailConfirmed { get; set; }

        [BindNever, ValidateNever]
        public string BirthdayDisplay { get; set; } = string.Empty;

        [Required, StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^\+?[1-9]\d{7,14}$", ErrorMessage = "Phone number must be in international format.")]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required, StringLength(64, MinimumLength = 10)]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "New password and confirmation don't match")]
        [Display(Name = "Confirm new password")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
