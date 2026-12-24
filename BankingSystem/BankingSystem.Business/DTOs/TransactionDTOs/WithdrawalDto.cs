using FluentValidation;

namespace BankingSystem.Business.DTOs.TransactionDTOs
{
    public record WithdrawalDto(int AccountId, decimal Amount, string? Description);

    public class WithdrawalDtoValidator : AbstractValidator<WithdrawalDto>
    {
        public WithdrawalDtoValidator()
        {
            RuleFor(x => x.AccountId).GreaterThan(0);

            RuleFor(x => x.Amount)
                .GreaterThan(0).WithMessage("Amount must be greater than 0.")
                .LessThanOrEqualTo(1_000_000m).WithMessage("Amount exceeds the maximum allowed.")
                .PrecisionScale(18, 2, true).WithMessage("Amount can have at most 2 decimal places.");

            RuleFor(x => x.Description).MaximumLength(200);
        }
    }
}
