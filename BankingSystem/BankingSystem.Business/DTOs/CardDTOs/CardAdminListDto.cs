using BankingSystem.Core.Enums;

namespace BankingSystem.Business.DTOs.CardDTOs
{
    public record CardAdminListDto(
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
}
