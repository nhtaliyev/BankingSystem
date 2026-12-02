using BankingSystem.MVC.Constants;
using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.PaginatedLists;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Areas.Admin.Controllers
{
    public class CustomersController : AdminControllerBase
    {
        private readonly IAdminApi _adminApi;

        public CustomersController(IAdminApi adminApi)
        {
            _adminApi = adminApi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default)
        {
            if (page < 1)
                page = 1;

            var result = await _adminApi.GetUsersAsync(page, PageSize, cancellationToken);

            return View(new CustomerListViewModel
            {
                Customers = result.ToPagedResult(user => user.ToViewModel())
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
        {
            // Sequential calls on purpose (a parallel burst could race on the token refresh).
            var user = await _adminApi.GetUserAsync(id, cancellationToken);
            var roles = await _adminApi.GetUserRolesAsync(id, cancellationToken);
            var accounts = await _adminApi.GetAccountsOfUserAsync(id, cancellationToken);

            var accountModels = new List<AdminAccountViewModel>();
            foreach (var account in accounts)
            {
                var cards = await _adminApi.GetCardsOfAccountAsync(account.Id, cancellationToken);

                accountModels.Add(new AdminAccountViewModel
                {
                    Id = account.Id,
                    AccountNumber = account.AccountNumber,
                    Balance = account.Balance,
                    Currency = account.Currency,
                    Status = account.Status,
                    Cards = cards.Select(card => new AdminCardViewModel
                    {
                        Id = card.Id,
                        CardNumberLast4 = card.CardNumberLast4,
                        ExpiryDate = card.ExpiryDate,
                        Status = card.Status,
                        Balance = card.Balance,
                        DailyLimit = card.DailyLimit,
                        RowVersion = card.RowVersion
                    }).ToList()
                });
            }

            return View(new UserDetailsViewModel
            {
                Id = user.AppUserId,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Birthday = user.Birthday,
                Roles = roles.ToList(),
                AssignableRoles = RoleNames.All.Except(roles).ToList(),
                Accounts = accountModels
            });
        }

        [HttpPost]
        public Task<IActionResult> Deactivate(string id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.DeactivateUserAsync(id, cancellationToken), "The customer has been deactivated.");

        [HttpPost]
        public Task<IActionResult> AssignRole(string id, string role, string? returnUrl, CancellationToken cancellationToken)
        {
            if (!RoleNames.All.Contains(role))
            {
                TempData["ErrorMessage"] = "Unknown role.";
                return Task.FromResult<IActionResult>(
                    Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Index)));
            }

            return ExecuteAsync(returnUrl, () => _adminApi.AssignRoleAsync(id, role, cancellationToken), $"Role '{role}' has been assigned.");
        }
    }
}
