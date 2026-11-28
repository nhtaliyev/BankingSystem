using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.Services.Portfolio;
using BankingSystem.MVC.ViewModels.Transactions;

namespace BankingSystem.MVC.Mapping
{
    public static class TransactionMappings
    {
        public static TransactionViewModel ToViewModel(this TransactionResponse transaction, UserPortfolio portfolio)
        {
            var fromMine = IsMine(transaction.FromAccountId, transaction.FromCardId, portfolio);
            var toMine = IsMine(transaction.ToAccountId, transaction.ToCardId, portfolio);

            var direction = fromMine && toMine ? TransactionDirection.Internal
                          : fromMine ? TransactionDirection.Outgoing
                          : TransactionDirection.Incoming;

            return new TransactionViewModel
            {
                Id = transaction.Id,
                CreatedAt = transaction.CreatedAt,
                Type = transaction.Type,
                Status = transaction.Status,
                Amount = transaction.Amount,
                Currency = transaction.Currency,
                Description = transaction.Description,
                Direction = direction,
                FromLabel = Label(transaction.FromAccountId, transaction.FromCardId, portfolio, "Bank"),
                ToLabel = Label(transaction.ToAccountId, transaction.ToCardId, portfolio, "-")
            };
        }

        private static bool IsMine(int? accountId, int? cardId, UserPortfolio portfolio) =>
            (accountId is int a && portfolio.OwnsAccount(a)) || (cardId is int c && portfolio.OwnsCard(c));

        private static string Label(int? accountId, int? cardId, UserPortfolio portfolio, string fallback)
        {
            if (accountId is int a) return portfolio.DescribeAccount(a);
            if (cardId is int c) return portfolio.DescribeCard(c);
            return fallback;
        }
    }
}
