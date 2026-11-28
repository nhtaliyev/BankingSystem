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
    }
}
