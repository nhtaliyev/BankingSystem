using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BankingSystem.MVC.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BankingSystem.MVC.ViewModels.Transactions
{
    public enum TransferDestination
    {
        Own,
        CardNumber,
        AccountNumber
    }

    // An account or card the customer can send from or to. The form's script reads the currency and the balance.
    public record TransferEndpointOption(string Value, string Label, Currency Currency, decimal Balance)
    {
        public string BalanceValue => Balance.ToString("0.00", CultureInfo.InvariantCulture);
    }

    public class TransferViewModel : IValidatableObject
    {
        // Identifies this one payment. It stays the same while the form is corrected or sent again, so the bank moves the
        // money once; opening the form again gives a new key, so the same amount can be sent on purpose.
        public Guid TransferKey { get; set; } = Guid.NewGuid();

        [Required(ErrorMessage = "Choose where the money comes from")]
        [Display(Name = "From")]
        public string? From { get; set; }

        public TransferDestination DestinationMode { get; set; } = TransferDestination.Own;

        [Display(Name = "To")]
        public string? To { get; set; }

        [Display(Name = "Recipient's card number")]
        public string? ToCardNumber { get; set; }

        [Display(Name = "Recipient's account number")]
        public string? ToAccountNumber { get; set; }

        [Required(ErrorMessage = "Enter an amount")]
        [Range(0.01, 1000000, ErrorMessage = "Amount must be between 0.01 and 1,000,000")]
        public decimal? Amount { get; set; }

        [StringLength(200)]
        public string? Description { get; set; }

        [BindNever, ValidateNever]
        public List<TransferEndpointOption> Endpoints { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DestinationMode == TransferDestination.Own)
            {
                if (string.IsNullOrWhiteSpace(To))
                    yield return new ValidationResult("Choose where the money goes", [nameof(To)]);
            }
            else if (DestinationMode == TransferDestination.CardNumber)
            {
                if (!CardNumberInput.TryParse(ToCardNumber, out _))
                    yield return new ValidationResult("Enter a valid card number (13 to 19 digits)", [nameof(ToCardNumber)]);
            }
            else if (!AccountNumberInput.TryParse(ToAccountNumber, out _))
            {
                yield return new ValidationResult("Enter a valid account number (10 digits)", [nameof(ToAccountNumber)]);
            }
        }
    }
}
