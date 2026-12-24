using System.ComponentModel.DataAnnotations;

namespace BankingSystem.MVC.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }
}
