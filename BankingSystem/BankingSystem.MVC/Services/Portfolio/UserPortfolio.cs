using BankingSystem.MVC.Enums;
using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.Portfolio
{
    public class UserPortfolio
    {
        private readonly Dictionary<int, AccountResponse> _accounts;
        private readonly Dictionary<int, CardResponse> _cards;

        public UserPortfolio(IEnumerable<AccountResponse> accounts, IEnumerable<CardResponse> cards)
        {
            _accounts = accounts.ToDictionary(a => a.Id);
            _cards = cards.ToDictionary(c => c.Id);
        }

        public IReadOnlyCollection<AccountResponse> Accounts => _accounts.Values;
        public IReadOnlyCollection<CardResponse> Cards => _cards.Values;

        public bool OwnsAccount(int id) => _accounts.ContainsKey(id);
        public bool OwnsCard(int id) => _cards.ContainsKey(id);

        public bool Owns(TransferEndpoint endpoint) =>
            endpoint.Kind == EndpointKind.Account ? OwnsAccount(endpoint.Id) : OwnsCard(endpoint.Id);

        public Currency? CurrencyOf(TransferEndpoint endpoint)
        {
            if (endpoint.Kind == EndpointKind.Account)
            {
                return _accounts.TryGetValue(endpoint.Id, out var account) ? account.Currency : null;
            }

            if (_cards.TryGetValue(endpoint.Id, out var card) && _accounts.TryGetValue(card.AccountId, out var cardAccount))
                return cardAccount.Currency;

            return null;
        }

        public string AccountLabel(AccountResponse account) => $"{account.AccountNumber} ({account.Currency})";

        public string CardLabel(CardResponse card)
        {
            var currency = _accounts.TryGetValue(card.AccountId, out var account) ? account.Currency.ToString() : "?";
            return $"Card •••• {card.CardNumberLast4} ({currency})";
        }

        public IEnumerable<AccountResponse> UsableAccounts() =>
            _accounts.Values.Where(a => a.Status == AccountStatus.Active);

        public IEnumerable<CardResponse> UsableCards(DateTime utcNow) =>
            _cards.Values.Where(c =>
                c.Status == CardStatus.Active
                && c.ExpiryDate > utcNow
                && _accounts.TryGetValue(c.AccountId, out var account)
                && account.Status == AccountStatus.Active);

        public string DescribeAccount(int id, string? last4 = null) =>
            _accounts.TryGetValue(id, out var account) ? AccountLabel(account)
            : last4 is null ? "Another customer's account" : $"Account •••• {last4}";

        public string DescribeCard(int id, string? last4 = null) =>
            _cards.TryGetValue(id, out var card) ? CardLabel(card)
            : last4 is null ? "Another customer's card" : $"Card •••• {last4}";
    }
}
