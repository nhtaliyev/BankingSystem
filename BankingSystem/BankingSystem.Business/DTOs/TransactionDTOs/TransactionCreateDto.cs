using BankingSystem.Business.DTOs.CardDTOs;
using BankingSystem.Business.Helpers;
using BankingSystem.Core.Enums;
using FluentValidation;
using System.ComponentModel.DataAnnotations;

namespace BankingSystem.Business.DTOs.TransactionDTOs
{
    public record TransactionCreateDto(
        int? FromAccountId,
        int? ToAccountId,
        int? FromCardId,
        int? ToCardId,
        decimal Amount,
        Currency? Currency,
        string? Description,
        string? ToCardNumber = null,
        string? ToAccountNumber = null
    );

    public class TransactionCreateDtoValidator : AbstractValidator<TransactionCreateDto>
    {
        public TransactionCreateDtoValidator()
        {
            RuleFor(x => x.Amount)
                .GreaterThan(0).WithMessage("Amount must be greater than 0.")
                .LessThanOrEqualTo(1_000_000m).WithMessage("Amount exceeds the maximum allowed.")
                .PrecisionScale(18, 2, true).WithMessage("Amount can have at most 2 decimal places.");

            RuleFor(x => x.Currency).NotNull().IsInEnum();
            RuleFor(x => x.Description).MaximumLength(200);

            RuleFor(x => x.ToCardNumber)
                .Must(number => CardNumberFormat.TryNormalize(number, out var digits) && CardNumberFormat.IsLuhnValid(digits))
                .When(x => !string.IsNullOrWhiteSpace(x.ToCardNumber))
                .WithMessage("Enter a valid card number.");

            RuleFor(x => x.ToAccountNumber)
                .Must(number => AccountNumberFormat.TryNormalize(number, out _))
                .When(x => !string.IsNullOrWhiteSpace(x.ToAccountNumber))
                .WithMessage("Enter a valid account number.");

            RuleFor(x => x)
                .Must(x => x.FromAccountId.HasValue ^ x.FromCardId.HasValue)
                .WithMessage("Specify exactly one source: an account or a card.")
                .Must(x => (x.ToAccountId.HasValue ? 1 : 0)
                         + (x.ToCardId.HasValue ? 1 : 0)
                         + (string.IsNullOrWhiteSpace(x.ToCardNumber) ? 0 : 1)
                         + (string.IsNullOrWhiteSpace(x.ToAccountNumber) ? 0 : 1) == 1)
                .WithMessage("Specify exactly one destination: an account, a card, a card number or an account number.")
                .Must(x => !(x.FromAccountId.HasValue && x.FromAccountId == x.ToAccountId)
                        && !(x.FromCardId.HasValue && x.FromCardId == x.ToCardId))
                .WithMessage("Source and destination cannot be the same.");
        }
    }

}
