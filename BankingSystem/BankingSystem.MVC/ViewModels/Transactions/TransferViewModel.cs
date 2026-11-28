using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BankingSystem.MVC.ViewModels.Transactions
{
    public class TransferViewModel
    {
        [Required(ErrorMessage = "Choose where the money comes from")]
        [Display(Name = "From")]
        public string? From { get; set; }

        [Required(ErrorMessage = "Choose where the money goes")]
        [Display(Name = "To")]
        public string? To { get; set; }

        [Required(ErrorMessage = "Enter an amount")]
        [Range(0.01, 1000000, ErrorMessage = "Amount must be between 0.01 and 1,000,000")]
        public decimal? Amount { get; set; }

        [StringLength(200)]
        public string? Description { get; set; }

        [BindNever, ValidateNever]
        public List<SelectListItem> Sources { get; set; } = [];

        [BindNever, ValidateNever]
        public List<SelectListItem> Destinations { get; set; } = [];
    }
}
