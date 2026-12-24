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
            var recent = await _transactionsApi.GetMineAsync(1, 5, cancellationToken);
            var portfolio = await _portfolioProvider.LoadAsync(cancellationToken);

            var openAccounts = portfolio.Accounts.Where(a => a.Status != AccountStatus.Closed).ToList();
            var cardMoney = portfolio.Cards.ToLookup(c => c.AccountId);

            return View(new HomeViewModel
            {
                UserName = User.Identity?.Name ?? string.Empty,
                // Money on a card is separate from its account's balance, so both count.
                Totals = openAccounts
                    .GroupBy(a => a.Currency)
                    .Select(g => new CurrencyTotal(g.Key, g.Sum(a => a.Balance + cardMoney[a.Id].Sum(c => c.Balance))))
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
                RecentTransactions = recent.Items.Select(t => t.ToViewModel(portfolio)).ToList()
            });
        }

        // Shown for responses that would otherwise be blank, such as an address that does not exist.
        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        [Route("/Home/Status/{code:int}")]
        public IActionResult Status(int code)
        {
            Response.StatusCode = code;

            return View("ApiError", code == StatusCodes.Status404NotFound
                ? new ErrorViewModel
                {
                    Title = "Page not found",
                    Message = "The address may be wrong, or the page may have been removed."
                }
                : new ErrorViewModel { Message = "Go back, reload the page and try again." });
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
