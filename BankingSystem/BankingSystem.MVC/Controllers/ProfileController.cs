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
        private readonly IAuthApi _authApi;

        public ProfileController(IProfileApi profileApi, IAuthApi authApi)
        {
            _profileApi = profileApi;
            _authApi = authApi;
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

            var phoneNumber = model.PhoneNumber.Trim();

            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

                await _profileApi.UpdateAsync(
                    userId,
                    new UpdateProfileRequest(model.FullName.Trim(), me.Email, phoneNumber, me.Birthday),
                    cancellationToken);
            }
            catch (ApiException ex) when (ex.IsBusinessRuleViolation)
            {
                ModelState.AddApiErrors(ex);
                return Redisplay(model, me);
            }

            // The API ends every session when the phone number changes, so this one no longer works either.
            if (!string.Equals(me.PhoneNumber, phoneNumber, StringComparison.Ordinal))
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["SuccessMessage"] = "Your details have been updated. Because your phone number changed, please log in again.";
                return RedirectToAction("Login", "Auth");
            }

            TempData["SuccessMessage"] = "Your details have been updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ResendConfirmation(CancellationToken cancellationToken)
        {
            try
            {
                await _authApi.ResendConfirmationAsync(cancellationToken);
                TempData["SuccessMessage"] = "We sent you a new confirmation link. It works for 24 hours.";
            }
            catch (ApiException ex) when (ex.IsBusinessRuleViolation)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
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
            model.EmailConfirmed = me.EmailConfirmed;
            model.BirthdayDisplay = me.Birthday.ToString("yyyy-MM-dd");
            return View(nameof(Index), model);
        }

        private static ProfilePageViewModel ToPage(UserResponse me) => new()
        {
            Email = me.Email,
            EmailConfirmed = me.EmailConfirmed,
            BirthdayDisplay = me.Birthday.ToString("yyyy-MM-dd"),
            FullName = me.FullName,
            PhoneNumber = me.PhoneNumber
        };
    }
}
