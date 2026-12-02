using BankingSystem.MVC.Enums;
using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.PaginatedLists;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Areas.Admin.Controllers
{
    public class CardsController : AdminControllerBase
    {
        private readonly IAdminApi _adminApi;

        public CardsController(IAdminApi adminApi)
        {
            _adminApi = adminApi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, CardStatus? status = null, CancellationToken cancellationToken = default)
        {
            if (page < 1)
                page = 1;

            var result = await _adminApi.GetCardsAsync(page, PageSize, status, cancellationToken);

            return View(new CardListViewModel
            {
                Cards = result.ToPagedResult(card => card.ToViewModel()),
                Status = status
            });
        }

        [HttpPost]
        public Task<IActionResult> Block(int id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.BlockCardAsync(id, cancellationToken), "The card has been blocked.");

        [HttpPost]
        public Task<IActionResult> Unblock(int id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.UnblockCardAsync(id, cancellationToken), "The card has been unblocked.");

        // daily limit is set by the bank
        [HttpPost]
        public Task<IActionResult> SetLimit(int id, decimal dailyLimit, uint rowVersion, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(
                returnUrl,
                () => _adminApi.SetCardDailyLimitAsync(id, new SetDailyLimitRequest(dailyLimit, rowVersion), cancellationToken),
                $"The daily limit is now {dailyLimit:N2}.");
    }
}
