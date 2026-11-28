using BankingSystem.MVC.Constants;
using BankingSystem.MVC.Services.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Areas.Admin.Controllers
{
    // Every admin controller inherits this, so the Area and the Admin-role requirement can't be forgotten.
    // This is only the first gate: the API checks the Admin role again on every admin call.
    [Area("Admin")]
    [Authorize(Roles = RoleNames.Admin)]
    public abstract class AdminControllerBase : Controller
    {
        protected async Task<IActionResult> ExecuteAsync(string userId, Func<Task> apiCall, string successMessage)
        {
            try
            {
                await apiCall();
                TempData["SuccessMessage"] = successMessage;
            }
            catch (ApiException ex) when (ex.IsBusinessRuleViolation)
            {
                TempData["ErrorMessage"] = ex.ToDisplayMessage();
            }

            return RedirectToAction("Details", "Users", new { area = "Admin", id = userId });
        }
    }
}
