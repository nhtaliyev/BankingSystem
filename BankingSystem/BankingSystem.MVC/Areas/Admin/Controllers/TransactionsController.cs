using BankingSystem.MVC.Enums;
using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.PaginatedLists;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Areas.Admin.Controllers
{
    public class TransactionsController : AdminControllerBase
    {
        private readonly IAdminApi _adminApi;

        public TransactionsController(IAdminApi adminApi)
        {
            _adminApi = adminApi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            int page = 1, TransactionType? type = null, TransactionStatus? status = null, CancellationToken cancellationToken = default)
        {
            if (page < 1)
                page = 1;

            var result = await _adminApi.GetTransactionsAsync(page, PageSize, type, status, cancellationToken);

            return View(new TransactionListViewModel
            {
                Transactions = result.ToPagedResult(t => t.ToViewModel()),
                Type = type,
                Status = status
            });
        }
    }
}
