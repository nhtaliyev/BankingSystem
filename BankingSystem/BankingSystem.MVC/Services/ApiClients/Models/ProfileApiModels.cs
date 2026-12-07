namespace BankingSystem.MVC.Services.ApiClients.Models
{
    public record UpdateProfileRequest(string FullName, string Email, string PhoneNumber, DateTime Birthday);

    public record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmNewPassword);
}
