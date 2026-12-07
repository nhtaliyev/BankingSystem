using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.Services.Http;
using BankingSystem.MVC.ViewModels.Profile;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BankingSystem.MVC.Controllers
{
    public class ProfileController : Controller
    {
        private readonly IProfileApi _profileApi;

        public ProfileController(IProfileApi profileApi)
        {
            _profileApi = profileApi;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var me = await _profileApi.GetMeAsync(cancellationToken);
            return View(ToPage(me));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(ProfilePageViewModel model, CancellationToken cancellationToken)
        {
            ModelState.Remove(nameof(model.CurrentPassword));
            ModelState.Remove(nameof(model.NewPassword));
            ModelState.Remove(nameof(model.ConfirmNewPassword));

            var me = await _profileApi.GetMeAsync(cancellationToken);

            if (!ModelState.IsValid)
                return Redisplay(model, me);

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                await _profileApi.UpdateAsync(
                    userId,
                    new UpdateProfileRequest(model.FullName.Trim(), me.Email, model.PhoneNumber.Trim(), me.Birthday),
                    cancellationToken);

                TempData["SuccessMessage"] = "Your details have been updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (ApiException ex) when (ex.IsBusinessRuleViolation)
            {
                ModelState.AddApiErrors(ex);
                return Redisplay(model, me);
            }
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ProfilePageViewModel model, CancellationToken cancellationToken)
        {
            ModelState.Remove(nameof(model.FullName));
            ModelState.Remove(nameof(model.PhoneNumber));

            if (!ModelState.IsValid)
                return Redisplay(model, await _profileApi.GetMeAsync(cancellationToken));

            try
            {
                await _profileApi.ChangePasswordAsync(
                    new ChangePasswordRequest(model.CurrentPassword, model.NewPassword, model.ConfirmNewPassword),
                    cancellationToken);
            }
            catch (ApiException ex) when (ex.IsBusinessRuleViolation)
            {
                ModelState.AddApiErrors(ex);
                return Redisplay(model, await _profileApi.GetMeAsync(cancellationToken));
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["SuccessMessage"] = "Your password has been changed. Please log in again.";
            return RedirectToAction("Login", "Auth");
        }

        private IActionResult Redisplay(ProfilePageViewModel model, UserResponse me)
        {
            model.Email = me.Email;
            model.BirthdayDisplay = me.Birthday.ToString("yyyy-MM-dd");
            return View(nameof(Index), model);
        }

        private static ProfilePageViewModel ToPage(UserResponse me) => new()
        {
            Email = me.Email,
            BirthdayDisplay = me.Birthday.ToString("yyyy-MM-dd"),
            FullName = me.FullName,
            PhoneNumber = me.PhoneNumber
        };
    }
}
