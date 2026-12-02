using BankingSystem.Core.Enums;

namespace BankingSystem.Business.DTOs.TransactionDTOs
{
    public record TransactionAdminListDto(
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
