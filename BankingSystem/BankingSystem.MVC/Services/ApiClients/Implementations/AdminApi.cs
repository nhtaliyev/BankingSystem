using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Implementations
{
    public class AdminApi : ApiClientBase, IAdminApi
    {
        public AdminApi(HttpClient http) : base(http) { }

        private static string Esc(string value) => Uri.EscapeDataString(value);

        // ───────────── Users ─────────────

        public Task<PagedResponse<UserResponse>> GetUsersAsync(int page, int pageSize, CancellationToken cancellationToken = default) =>
            SendAsync<PagedResponse<UserResponse>>(HttpMethod.Get, $"api/users?page={page}&pageSize={pageSize}", cancellationToken: cancellationToken);

        public Task<UserResponse> GetUserAsync(string userId, CancellationToken cancellationToken = default) =>
            SendAsync<UserResponse>(HttpMethod.Get, $"api/users/{Esc(userId)}", cancellationToken: cancellationToken);

        public async Task<IReadOnlyList<string>> GetUserRolesAsync(string userId, CancellationToken cancellationToken = default) =>
            await SendAsync<List<string>>(HttpMethod.Get, $"api/users/{Esc(userId)}/roles", cancellationToken: cancellationToken);

        public Task DeactivateUserAsync(string userId, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Post, $"api/users/{Esc(userId)}/deactivate", cancellationToken: cancellationToken);

        public Task AssignRoleAsync(string userId, string role, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Post, $"api/users/{Esc(userId)}/roles/{Esc(role)}", cancellationToken: cancellationToken);

        // ───────────── Accounts ─────────────

        public async Task<IReadOnlyList<AccountResponse>> GetAccountsOfUserAsync(string userId, CancellationToken cancellationToken = default) =>
            await SendAsync<List<AccountResponse>>(HttpMethod.Get, $"api/accounts/user/{Esc(userId)}", cancellationToken: cancellationToken);

        public Task BlockAccountAsync(int accountId, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Post, $"api/accounts/{accountId}/block", cancellationToken: cancellationToken);

        public Task UnblockAccountAsync(int accountId, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Post, $"api/accounts/{accountId}/unblock", cancellationToken: cancellationToken);

        public Task DepositAsync(DepositRequest request, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Post, "api/transactions/deposit", request, cancellationToken);

        // ───────────── Cards ─────────────

        public async Task<IReadOnlyList<CardResponse>> GetCardsOfAccountAsync(int accountId, CancellationToken cancellationToken = default) =>
            await SendAsync<List<CardResponse>>(HttpMethod.Get, $"api/cards/account/{accountId}", cancellationToken: cancellationToken);

        public Task BlockCardAsync(int cardId, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Post, $"api/cards/{cardId}/block", cancellationToken: cancellationToken);

        public Task UnblockCardAsync(int cardId, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Post, $"api/cards/{cardId}/unblock", cancellationToken: cancellationToken);

        public Task SetCardDailyLimitAsync(int cardId, SetDailyLimitRequest request, CancellationToken cancellationToken = default) =>
            SendAsync(HttpMethod.Put, $"api/cards/{cardId}", request, cancellationToken);
    }
}
