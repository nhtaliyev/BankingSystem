using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Implementations;

public class AuthApi : ApiClientBase, IAuthApi
{
    public AuthApi(HttpClient http) : base(http) { }

    public Task<TokenResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default) =>
        SendAsync<TokenResponse>(HttpMethod.Post, "api/auth/login", request, cancellationToken);

    public Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/auth/register", request, cancellationToken);

    public Task LogoutAsync(CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/auth/logout", cancellationToken: cancellationToken);

    public Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/auth/forgot-password", request, cancellationToken);

    public Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/auth/reset-password", request, cancellationToken);

    public Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/auth/confirm-email", request, cancellationToken);

    public Task ResendConfirmationAsync(CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "api/auth/resend-confirmation", cancellationToken: cancellationToken);
}