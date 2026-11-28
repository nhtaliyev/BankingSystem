using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.Portfolio
{
    public class PortfolioProvider : IPortfolioProvider
    {
        private readonly IAccountsApi _accountsApi;
        private readonly ICardsApi _cardsApi;

        public PortfolioProvider(IAccountsApi accountsApi, ICardsApi cardsApi)
        {
            _accountsApi = accountsApi;
            _cardsApi = cardsApi;
        }

        public async Task<UserPortfolio> LoadAsync(CancellationToken cancellationToken = default)
        {
            var accounts = await _accountsApi.GetMineAsync(cancellationToken);

            var cards = new List<CardResponse>();
            foreach (var account in accounts)
                cards.AddRange(await _cardsApi.GetByAccountAsync(account.Id, cancellationToken));

            return new UserPortfolio(accounts, cards);
        }
    }
}
