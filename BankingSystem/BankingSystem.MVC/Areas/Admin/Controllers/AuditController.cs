using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.PaginatedLists;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Areas.Admin.Controllers
{
    public class AuditController : AdminControllerBase
    {
        private readonly IAdminApi _adminApi;

        public AuditController(IAdminApi adminApi)
        {
            _adminApi = adminApi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, string? userId = null, CancellationToken cancellationToken = default)
        {
            var result = await _adminApi.GetAuditLogAsync(page, PageSize, userId, cancellationToken);

            return View(new AuditLogViewModel
            {
                Entries = result.ToPagedResult(entry => entry.ToViewModel()),
                UserId = userId
            });
        }
    }
}
