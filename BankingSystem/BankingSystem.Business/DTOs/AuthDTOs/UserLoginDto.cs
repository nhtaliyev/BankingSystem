using FluentValidation;

namespace BankingSystem.Business.DTOs.AuthDTOs
{
    public record UserLoginDto(string Email, string Password, bool RememberMe);

    public class UserLoginDtoValidator : AbstractValidator<UserLoginDto>
    {
        public UserLoginDtoValidator()
        {
            RuleFor(x => x.Email).NotNull().NotEmpty().MaximumLength(256);

            RuleFor(x => x.Password).NotEmpty().NotNull();
        }
    }
}
