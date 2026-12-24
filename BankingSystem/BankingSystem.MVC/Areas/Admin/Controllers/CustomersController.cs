using BankingSystem.MVC.Constants;
using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.PaginatedLists;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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
        public async Task<IActionResult> Index(int page = 1, string? search = null, CancellationToken cancellationToken = default)
        {
            if (page < 1)
                page = 1;

            var result = await _adminApi.GetUsersAsync(page, PageSize, search, cancellationToken);

            return View(new CustomerListViewModel
            {
                Customers = result.ToPagedResult(user => user.ToViewModel()),
                Search = search
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
        {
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
                IsDeactivated = user.IsDeactivated,
                IsSelf = user.AppUserId == User.FindFirstValue(ClaimTypes.NameIdentifier),
                ViewerIsSuperAdmin = User.IsInRole(RoleNames.SuperAdmin),
                Accounts = accountModels
            });
        }

        [HttpPost]
        public Task<IActionResult> Deactivate(string id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.DeactivateUserAsync(id, cancellationToken), "The customer has been deactivated.");

        [HttpPost]
        public Task<IActionResult> Reactivate(string id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.ReactivateUserAsync(id, cancellationToken), "The customer has been reactivated.");

        [HttpPost]
        [Authorize(Roles = RoleNames.SuperAdmin)]
        public Task<IActionResult> MakeAdmin(string id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.AssignRoleAsync(id, RoleNames.Admin, cancellationToken), "The customer is now an administrator. The admin area appears the next time they log in.");

        [HttpPost]
        [Authorize(Roles = RoleNames.SuperAdmin)]
        public Task<IActionResult> RemoveAdmin(string id, string? returnUrl, CancellationToken cancellationToken) =>
            ExecuteAsync(returnUrl, () => _adminApi.RemoveRoleAsync(id, RoleNames.Admin, cancellationToken),
                "The Admin role has been removed and the user has been signed out.");
    }
}
