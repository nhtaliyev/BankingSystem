using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Areas.Admin.Controllers
{
    public class AccountsController : AdminControllerBase
    {
        private readonly IAdminApi _adminApi;

        public AccountsController(IAdminApi adminApi)
        {
            _adminApi = adminApi;
        }

        [HttpPost]
        public Task<IActionResult> Block(int id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.BlockAccountAsync(id, cancellationToken), "The account has been blocked.");

        [HttpPost]
        public Task<IActionResult> Unblock(int id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.UnblockAccountAsync(id, cancellationToken), "The account has been unblocked.");

        [HttpPost]
        public Task<IActionResult> Deposit(int id, decimal amount, string? description, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(
                returnUrl,
                () => _adminApi.DepositAsync(
                    new DepositRequest(id, amount, string.IsNullOrWhiteSpace(description) ? null : description.Trim()),
                    cancellationToken),
                $"Deposited {amount:N2}.");

        [HttpPost]
        public Task<IActionResult> Withdraw(int id, decimal amount, string? description, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(
                returnUrl,
                () => _adminApi.WithdrawAsync(
                    new WithdrawalRequest(id, amount, string.IsNullOrWhiteSpace(description) ? null : description.Trim()),
                    cancellationToken),
                $"Withdrew {amount:N2}.");
    }
}
