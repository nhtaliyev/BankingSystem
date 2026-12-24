using BankingSystem.MVC.Enums;

namespace BankingSystem.MVC.Services.ApiClients.Models
{
    public record TransferRequest(
        int? FromAccountId,
        int? ToAccountId,
        int? FromCardId,
        int? ToCardId,
        decimal Amount,
        Currency Currency,
        string? Description,
        string? ToCardNumber = null,
        string? ToAccountNumber = null);

    public record TransactionResponse(
        int Id,
        int? FromAccountId,
        int? ToAccountId,
        int? FromCardId,
        int? ToCardId,
        decimal Amount,
        Currency Currency,
        TransactionType Type,
        TransactionStatus Status,
        string? Description,
        DateTime CreatedAt,
        string? FromAccountLast4 = null,
        string? FromCardLast4 = null,
        string? ToAccountLast4 = null,
        string? ToCardLast4 = null);
}
