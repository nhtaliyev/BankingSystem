using BankingSystem.MVC.Enums;
using BankingSystem.MVC.PaginatedLists;

namespace BankingSystem.MVC.ViewModels.Admin
{
    public class CustomerListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool IsDeactivated { get; set; }
    }

    public class CardListItemViewModel
    {
        public int Id { get; set; }
        public string CardNumberLast4 { get; set; } = string.Empty;
        public DateTime ExpiryDate { get; set; }
        public CardStatus Status { get; set; }
        public decimal Balance { get; set; }
        public decimal DailyLimit { get; set; }
        public uint RowVersion { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public Currency Currency { get; set; }
        public string OwnerId { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;

        public string MaskedNumber => $"•••• •••• •••• {CardNumberLast4}";
        public string ExpiryDisplay => ExpiryDate.ToString("MM/yy");

        public bool CanBlock => Status is CardStatus.Active or CardStatus.Frozen;
        public bool CanUnblock => Status == CardStatus.Blocked;
        public bool CanSetLimit => Status is CardStatus.Active or CardStatus.Frozen;
    }

    public class TransactionListItemViewModel
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public TransactionType Type { get; set; }
        public TransactionStatus Status { get; set; }
        public decimal Amount { get; set; }
        public Currency Currency { get; set; }
        public string? Description { get; set; }
        public string FromLabel { get; set; } = string.Empty;
        public string ToLabel { get; set; } = string.Empty;

        public string CreatedAtDisplay => CreatedAt.ToString("yyyy-MM-dd HH:mm") + " UTC";

        private const int DescriptionPreviewLength = 30;

        public bool HasLongDescription => Description is { Length: > DescriptionPreviewLength };

        public string DescriptionPreview
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Description))
                    return string.Empty;
                if (!HasLongDescription)
                    return Description;

                var length = DescriptionPreviewLength;
                if (char.IsLowSurrogate(Description[length]))
                    length--;

                return Description[..length].TrimEnd() + "…";
            }
        }
    }

    public class CustomerListViewModel
    {
        public PagedResult<CustomerListItemViewModel> Customers { get; set; } = new();
        public string? Search { get; set; }
    }

    public class CardListViewModel
    {
        public PagedResult<CardListItemViewModel> Cards { get; set; } = new();
        public CardStatus? Status { get; set; }
    }

    public class TransactionListViewModel
    {
        public PagedResult<TransactionListItemViewModel> Transactions { get; set; } = new();
        public TransactionType? Type { get; set; }
        public TransactionStatus? Status { get; set; }
    }

    public class AuditEntryViewModel
    {
        public DateTime CreatedAt { get; set; }
        public string Action { get; set; } = string.Empty;
        public string ActorUserId { get; set; } = string.Empty;
        public string ActorName { get; set; } = string.Empty;
        public string TargetUserId { get; set; } = string.Empty;
        public string TargetName { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;

        public string CreatedAtDisplay => CreatedAt.ToString("yyyy-MM-dd HH:mm") + " UTC";

        // "CardLimitChanged" -> "Card limit changed"
        public string ActionDisplay => string.Concat(
            Action.Select((c, i) => i > 0 && char.IsUpper(c) ? $" {char.ToLowerInvariant(c)}" : c.ToString()));
    }

    public class AuditLogViewModel
    {
        public PagedResult<AuditEntryViewModel> Entries { get; set; } = new();
        public string? UserId { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public int CustomerCount { get; set; }
        public int CardCount { get; set; }
        public int TransactionCount { get; set; }
        public int BlockedCardCount { get; set; }
        public List<TransactionListItemViewModel> RecentTransactions { get; set; } = [];
    }
}
