using BankingSystem.MVC.Enums;

namespace BankingSystem.MVC.ViewModels.Transactions
{
    public enum TransactionDirection
    {
        Incoming,
        Outgoing,
        Internal
    }

    public class TransactionViewModel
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
        public TransactionDirection Direction { get; set; }

        public string CreatedAtDisplay => CreatedAt.ToString("yyyy-MM-dd HH:mm") + " UTC";

        public string AmountDisplay => Direction switch
        {
            TransactionDirection.Incoming => $"+{Amount:N2}",
            TransactionDirection.Outgoing => $"-{Amount:N2}",
            _ => Amount.ToString("N2")
        };

        public string AmountCssClass => Direction switch
        {
            TransactionDirection.Incoming => "text-success",
            TransactionDirection.Outgoing => "text-danger",
            _ => string.Empty
        };

        public string Title => Type is TransactionType.Deposit or TransactionType.Withdrawal
            ? Type.ToString()
            : Direction switch
            {
                TransactionDirection.Outgoing => $"To {ToLabel}",
                TransactionDirection.Incoming => $"From {FromLabel}",
                _ => "Between your own accounts"
            };

        public string Subtitle => string.IsNullOrWhiteSpace(Description)
            ? CreatedAtDisplay
            : $"{Description} - {CreatedAtDisplay}";

        public string IconName => Direction switch
        {
            TransactionDirection.Incoming => "bi-arrow-down-left",
            TransactionDirection.Outgoing => "bi-arrow-up-right",
            _ => "bi-arrow-left-right"
        };

        public string IconCssClass => Direction switch
        {
            TransactionDirection.Incoming => "tx-icon--in",
            TransactionDirection.Outgoing => "tx-icon--out",
            _ => "tx-icon--internal"
        };
    }
}
