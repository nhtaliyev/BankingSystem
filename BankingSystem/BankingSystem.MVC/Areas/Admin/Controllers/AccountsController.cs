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
        public Task<IActionResult> Withdraw(int id, decimal amount, string? description, Guid withdrawalKey, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(
                returnUrl,
                () => WithdrawOnceAsync(
                    new WithdrawalRequest(id, amount, string.IsNullOrWhiteSpace(description) ? null : description.Trim()),
                    withdrawalKey, cancellationToken),
                $"Withdrew {amount:N2}.");

        private Task DepositOnceAsync(DepositRequest request, Guid depositKey, CancellationToken cancellationToken) =>
            MoveOnceAsync(depositKey, "deposit", () => _adminApi.DepositAsync(request, depositKey, cancellationToken));

        private Task WithdrawOnceAsync(WithdrawalRequest request, Guid withdrawalKey, CancellationToken cancellationToken) =>
            MoveOnceAsync(withdrawalKey, "withdrawal", () => _adminApi.WithdrawAsync(request, withdrawalKey, cancellationToken));

        private static async Task MoveOnceAsync(Guid key, string kind, Func<Task> apiCall)
        {
            if (key == Guid.Empty)
                throw new ApiException(HttpStatusCode.BadRequest, "This form has expired. Please try again.");

            try
            {
                await apiCall();
            }
            catch (ApiException ex) when (ex.IsOutcomeUnknown)
            {
                throw new ApiException(HttpStatusCode.UnprocessableEntity,
                    $"We could not confirm whether the {kind} went through. Check the balance before you try again.", ex);
            }
        }
    }
}
