using BankingSystem.MVC.Enums;

namespace BankingSystem.MVC.Services.ApiClients.Models
{
    public record UserResponse(string AppUserId, string FullName, string Email, string PhoneNumber, DateTime Birthday, bool IsDeactivated, bool EmailConfirmed);

    public record PagedResponse<T>(List<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);

    public record DepositRequest(int AccountId, decimal Amount, string? Description);

    public record WithdrawalRequest(int AccountId, decimal Amount, string? Description);

    public record AuditEntryResponse(
        int Id,
        string Action,
        string ActorUserId,
        string ActorName,
        string TargetUserId,
        string TargetName,
        string Details,
        DateTime CreatedAt);

    public record SetDailyLimitRequest(decimal DailyLimit, uint RowVersion);

    public record CardAdminResponse(
        int Id,
        string CardNumberLast4,
        DateTime ExpiryDate,
        CardStatus Status,
        decimal Balance,
        decimal DailyLimit,
        uint RowVersion,
        int AccountId,
        string AccountNumber,
        Currency Currency,
        string OwnerId,
        string OwnerName);

    public record TransactionAdminResponse(
        int Id,
        TransactionType Type,
        TransactionStatus Status,
        decimal Amount,
        Currency Currency,
        string? Description,
        DateTime CreatedAt,
        string? FromAccountNumber,
        string? FromCardLast4,
        string? FromOwnerName,
        string? ToAccountNumber,
        string? ToCardLast4,
        string? ToOwnerName);
}
