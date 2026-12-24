using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.Services.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;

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
        public Task<IActionResult> Deposit(int id, decimal amount, string? description, Guid depositKey, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(
                returnUrl,
                () => DepositOnceAsync(
                    new DepositRequest(id, amount, string.IsNullOrWhiteSpace(description) ? null : description.Trim()),
                    depositKey, cancellationToken),
                $"Deposited {amount:N2}.");

        [HttpPost]
        public Task<IActionResult> Withdraw(int id, decimal amount, string? description, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(
                returnUrl,
                () => _adminApi.WithdrawAsync(
                    new WithdrawalRequest(id, amount, string.IsNullOrWhiteSpace(description) ? null : description.Trim()),
                    cancellationToken),
                $"Withdrew {amount:N2}.");

        private async Task DepositOnceAsync(DepositRequest request, Guid depositKey, CancellationToken cancellationToken)
        {
            if (depositKey == Guid.Empty)
                throw new ApiException(HttpStatusCode.BadRequest, "This form has expired. Please try again.");

            try
            {
                await _adminApi.DepositAsync(request, depositKey, cancellationToken);
            }
            catch (ApiException ex) when (ex.IsOutcomeUnknown)
            {
                throw new ApiException(HttpStatusCode.UnprocessableEntity,
                    "We could not confirm whether the deposit went through. Check the balance before you try again.", ex);
            }
        }
    }
}
