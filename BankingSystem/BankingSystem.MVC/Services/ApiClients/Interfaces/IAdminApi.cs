using BankingSystem.MVC.Enums;
using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Interfaces
{
    public interface IAdminApi
    {
        Task<PagedResponse<UserResponse>> GetUsersAsync(int page, int pageSize, string? search = null, CancellationToken cancellationToken = default);
        Task<UserResponse> GetUserAsync(string userId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<string>> GetUserRolesAsync(string userId, CancellationToken cancellationToken = default);
        Task DeactivateUserAsync(string userId, CancellationToken cancellationToken = default);
        Task ReactivateUserAsync(string userId, CancellationToken cancellationToken = default);
        Task AssignRoleAsync(string userId, string role, CancellationToken cancellationToken = default);
        Task RemoveRoleAsync(string userId, string role, CancellationToken cancellationToken = default);

        Task<PagedResponse<CardAdminResponse>> GetCardsAsync(int page, int pageSize, CardStatus? status, CancellationToken cancellationToken = default);
        Task<PagedResponse<TransactionAdminResponse>> GetTransactionsAsync(int page, int pageSize, TransactionType? type, TransactionStatus? status, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AccountResponse>> GetAccountsOfUserAsync(string userId, CancellationToken cancellationToken = default);
        Task BlockAccountAsync(int accountId, CancellationToken cancellationToken = default);
        Task UnblockAccountAsync(int accountId, CancellationToken cancellationToken = default);
        Task DepositAsync(DepositRequest request, Guid idempotencyKey, CancellationToken cancellationToken = default);
        Task WithdrawAsync(WithdrawalRequest request, Guid idempotencyKey, CancellationToken cancellationToken = default);

        Task<PagedResponse<AuditEntryResponse>> GetAuditLogAsync(int page, int pageSize, string? userId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<CardResponse>> GetCardsOfAccountAsync(int accountId, CancellationToken cancellationToken = default);
        Task BlockCardAsync(int cardId, CancellationToken cancellationToken = default);
        Task UnblockCardAsync(int cardId, CancellationToken cancellationToken = default);
        Task SetCardDailyLimitAsync(int cardId, SetDailyLimitRequest request, CancellationToken cancellationToken = default);
    }
}
