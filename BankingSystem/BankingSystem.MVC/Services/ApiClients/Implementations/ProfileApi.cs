using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Implementations
{
    public class ProfileApi : ApiClientBase, IProfileApi
    {
        public ProfileApi(HttpClient http) : base(http) { }

        public Task<UserResponse> GetMeAsync(CancellationToken cancellationToken = default) =>
            SendAsync<UserResponse>(HttpMethod.Get, "api/users/me", cancellationToken: cancellationToken);

        public Task UpdateAsync(string userId, UpdateProfileRequest request, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Put, $"api/users/{Uri.EscapeDataString(userId)}", request, cancellationToken);

        public Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Post, "api/auth/change-password", request, cancellationToken);
    }
}
