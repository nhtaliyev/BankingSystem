using BankingSystem.MVC.Constants;
using BankingSystem.MVC.Services.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = RoleNames.Admin)]
    public abstract class AdminControllerBase : Controller
    {
        protected const int PageSize = 10;

        protected async Task<IActionResult> ExecuteAsync(string? returnUrl, Func<Task> apiCall, string successMessage)
        {
            try
            {
                await apiCall();
                TempData["SuccessMessage"] = successMessage;
            }
            catch (ApiException ex) when (ex.IsBusinessRuleViolation)
            {
                var hint = ex.IsConflict ? " Someone else may have just changed it; the list shows the latest state." : string.Empty;
                TempData["ErrorMessage"] = ex.ToDisplayMessage() + hint;
            }

            return Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl!)
                : RedirectToAction("Index", "Home", new { area = "Admin" });
        }
    }
}
