using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.ViewModels.Admin;

namespace BankingSystem.MVC.Mapping
{
    public static class AdminMappings
    {
        public static CustomerListItemViewModel ToViewModel(this UserResponse user) => new()
        {
            Id = user.AppUserId,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            IsDeactivated = user.IsDeactivated
        };

        public static CardListItemViewModel ToViewModel(this CardAdminResponse card) => new()
        {
            Id = card.Id,
            CardNumberLast4 = card.CardNumberLast4,
            ExpiryDate = card.ExpiryDate,
            Status = card.Status,
            Balance = card.Balance,
            DailyLimit = card.DailyLimit,
            RowVersion = card.RowVersion,
            AccountNumber = card.AccountNumber,
            Currency = card.Currency,
            OwnerId = card.OwnerId,
            OwnerName = card.OwnerName
        };

        public static TransactionListItemViewModel ToViewModel(this TransactionAdminResponse transaction) => new()
        {
            Id = transaction.Id,
            CreatedAt = transaction.CreatedAt,
            Type = transaction.Type,
            Status = transaction.Status,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Description = transaction.Description,
            FromLabel = Label(transaction.FromAccountNumber, transaction.FromCardLast4, transaction.FromOwnerName, "Bank"),
            ToLabel = Label(transaction.ToAccountNumber, transaction.ToCardLast4, transaction.ToOwnerName, "Bank")
        };

        public static AuditEntryViewModel ToViewModel(this AuditEntryResponse entry) => new()
        {
            CreatedAt = entry.CreatedAt,
            Action = entry.Action,
            ActorUserId = entry.ActorUserId,
            ActorName = entry.ActorName,
            TargetUserId = entry.TargetUserId,
            TargetName = entry.TargetName,
            Details = entry.Details
        };

        private static string Label(string? accountNumber, string? cardLast4, string? ownerName, string fallback)
        {
            var owner = string.IsNullOrWhiteSpace(ownerName) ? string.Empty : $" - {ownerName}";

            if (accountNumber is not null) return $"{accountNumber}{owner}";
            if (cardLast4 is not null) return $"Card •••• {cardLast4}{owner}";
            return fallback;
        }
    }
}
