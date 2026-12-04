using BankingSystem.MVC.Enums;
using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.Portfolio;
using BankingSystem.MVC.ViewModels;
using BankingSystem.MVC.ViewModels.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace BankingSystem.MVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ITransactionsApi _transactionsApi;
        private readonly IPortfolioProvider _portfolioProvider;

        public HomeController(ITransactionsApi transactionsApi, IPortfolioProvider portfolioProvider)
        {
            _transactionsApi = transactionsApi;
            _portfolioProvider = portfolioProvider;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var transactions = await _transactionsApi.GetMineAsync(cancellationToken);
            var portfolio = await _portfolioProvider.LoadAsync(cancellationToken);

            var openAccounts = portfolio.Accounts.Where(a => a.Status != AccountStatus.Closed).ToList();

            return View(new HomeViewModel
            {
                UserName = User.Identity?.Name ?? string.Empty,
                Totals = openAccounts
                    .GroupBy(a => a.Currency)
                    .Select(g => new CurrencyTotal(g.Key, g.Sum(a => a.Balance)))
                    .OrderBy(t => t.Currency)
                    .ToList(),
                Accounts = openAccounts
                    .Take(6)
                    .Select(a => new AccountViewModel
                    {
                        Id = a.Id,
                        AccountNumber = a.AccountNumber,
                        Balance = a.Balance,
                        Currency = a.Currency,
                        Status = a.Status
                    })
                    .ToList(),
                ActiveCardCount = portfolio.Cards.Count(c => c.Status == CardStatus.Active),
                RecentTransactions = transactions.Take(5).Select(t => t.ToViewModel(portfolio)).ToList()
            });
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
