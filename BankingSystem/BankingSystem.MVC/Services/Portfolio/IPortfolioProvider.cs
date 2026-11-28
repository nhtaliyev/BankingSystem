namespace BankingSystem.MVC.Services.Portfolio
{
    public interface IPortfolioProvider
    {
        Task<UserPortfolio> LoadAsync(CancellationToken cancellationToken = default);

    }
}
