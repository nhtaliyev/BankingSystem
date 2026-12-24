using BankingSystem.MVC.Enums;
using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Areas.Admin.Controllers
{
    public class HomeController : AdminControllerBase
    {
        private readonly IAdminApi _adminApi;

        public HomeController(IAdminApi adminApi)
        {
            _adminApi = adminApi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var customers = await _adminApi.GetUsersAsync(1, 1, cancellationToken: cancellationToken);
            var cards = await _adminApi.GetCardsAsync(1, 1, null, cancellationToken);
            var blockedCards = await _adminApi.GetCardsAsync(1, 1, CardStatus.Blocked, cancellationToken);
            var transactions = await _adminApi.GetTransactionsAsync(1, 8, null, null, cancellationToken);

            return View(new AdminDashboardViewModel
            {
                CustomerCount = customers.TotalCount,
                CardCount = cards.TotalCount,
                BlockedCardCount = blockedCards.TotalCount,
                TransactionCount = transactions.TotalCount,
                RecentTransactions = transactions.Items.Select(t => t.ToViewModel()).ToList()
            });
        }
    }
}
