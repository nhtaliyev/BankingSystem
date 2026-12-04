using BankingSystem.MVC.Enums;
using BankingSystem.MVC.ViewModels.Accounts;
using BankingSystem.MVC.ViewModels.Transactions;

namespace BankingSystem.MVC.ViewModels
{
    public record CurrencyTotal(Currency Currency, decimal Total);

    public class HomeViewModel
    {
        public string UserName { get; set; } = string.Empty;

        public List<CurrencyTotal> Totals { get; set; } = [];

        public List<AccountViewModel> Accounts { get; set; } = [];
        public int ActiveCardCount { get; set; }
        public List<TransactionViewModel> RecentTransactions { get; set; } = [];
    }
}
