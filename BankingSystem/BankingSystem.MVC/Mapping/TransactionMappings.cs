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
                FromLabel = Label(transaction.FromAccountId, transaction.FromCardId, transaction.FromAccountLast4, transaction.FromCardLast4, portfolio),
                ToLabel = Label(transaction.ToAccountId, transaction.ToCardId, transaction.ToAccountLast4, transaction.ToCardLast4, portfolio)
            };
        }

        private static bool IsMine(int? accountId, int? cardId, UserPortfolio portfolio) =>
            (accountId is int a && portfolio.OwnsAccount(a)) || (cardId is int c && portfolio.OwnsCard(c));

        private static string Label(int? accountId, int? cardId, string? accountLast4, string? cardLast4, UserPortfolio portfolio)
        {
            if (accountId is int a) return portfolio.DescribeAccount(a, accountLast4);
            if (cardId is int c) return portfolio.DescribeCard(c, cardLast4);
            return "Bank"; // the other side of a deposit or a withdrawal
        }
    }
}
