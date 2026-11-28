using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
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

        [HttpPost]
        public Task<IActionResult> Block(int id, string userId, CancellationToken cancellationToken) =>
            ExecuteAsync(userId, () => _adminApi.BlockCardAsync(id, cancellationToken), "The card has been blocked.");

        [HttpPost]
        public Task<IActionResult> Unblock(int id, string userId, CancellationToken cancellationToken) =>
            ExecuteAsync(userId, () => _adminApi.UnblockCardAsync(id, cancellationToken), "The card has been unblocked.");

        [HttpPost]
        public Task<IActionResult> SetLimit(int id, string userId, decimal dailyLimit, uint rowVersion, CancellationToken cancellationToken) =>
            ExecuteAsync(
                userId,
                () => _adminApi.SetCardDailyLimitAsync(id, new SetDailyLimitRequest(dailyLimit, rowVersion), cancellationToken),
                $"The daily limit is now {dailyLimit:N2}.");
    }
}
