namespace BankingSystem.MVC.Services.ApiClients.Models;

public record LoginRequest(string Email, string Password, bool RememberMe);

public record RegisterRequest(
    string FullName, string Email, string Password, string ConfirmPassword,
    string PhoneNumber, DateTime Birthday);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Token, string NewPassword, string ConfirmNewPassword);

public record ConfirmEmailRequest(string UserId, string Token);

public record RefreshRequest(string AccessToken, string RefreshToken);

public record TokenResponse(string AccessToken, DateTime ExpireDate, string RefreshToken);
