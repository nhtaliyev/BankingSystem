using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.Services.Auth;
using BankingSystem.MVC.Services.Http;
using BankingSystem.MVC.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace BankingSystem.MVC.Controllers;

public class AuthController : Controller
{
    private readonly IAuthApi _authApi;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthApi authApi, ILogger<AuthController> logger)
    {
        _authApi = authApi;
        _logger = logger;
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var tokens = await _authApi.LoginAsync(
                new LoginRequest(model.Email, model.Password, model.RememberMe), cancellationToken);

            await SignInAsync(tokens, model.RememberMe);

            return Url.IsLocalUrl(model.ReturnUrl)
                ? LocalRedirect(model.ReturnUrl!)
                : RedirectToAction("Index", "Home");
        }
        catch (ApiException ex)
        {
            ModelState.AddApiErrors(ex);
            return View(model);
        }
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new RegisterViewModel());
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _authApi.RegisterAsync(
                new RegisterRequest(
                    model.FullName,
                    model.Email,
                    model.Password,
                    model.ConfirmPassword,
                    model.PhoneNumber,
                    model.Birthday!.Value),
                cancellationToken);

            TempData["SuccessMessage"] = "Your account has been created and you can log in now. We also sent you an email to confirm your address.";
            return RedirectToAction(nameof(Login));
        }
        catch (ApiException ex)
        {
            ModelState.AddApiErrors(ex);
            return View(model);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        try
        {
            await _authApi.LogoutAsync(cancellationToken);
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "API logout failed; signing out locally anyway");
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _authApi.ForgotPasswordAsync(new ForgotPasswordRequest(model.Email), cancellationToken);
            return RedirectToAction(nameof(ForgotPasswordSent));
        }
        catch (ApiException ex)
        {
            ModelState.AddApiErrors(ex);
            return View(model);
        }
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPasswordSent() => View();

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
        {
            TempData["ErrorMessage"] = "This link is incomplete. Ask for a new one.";
            return RedirectToAction(nameof(ForgotPassword));
        }

        ModelState.Clear();
        return View(new ResetPasswordViewModel { Email = email, Token = token });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _authApi.ResetPasswordAsync(
                new ResetPasswordRequest(model.Email, model.Token, model.NewPassword, model.ConfirmNewPassword),
                cancellationToken);
        }
        catch (ApiException ex)
        {
            ModelState.AddApiErrors(ex);
            return View(model);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["SuccessMessage"] = "Your password has been changed. You can log in now.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ConfirmEmail(string? userId, string? token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
        {
            TempData["ErrorMessage"] = "This link is incomplete. Log in and ask for a new one on your profile page.";
            return RedirectToAction(nameof(Login));
        }

        return View(new ConfirmEmailViewModel { UserId = userId, Token = token });
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailViewModel model, CancellationToken cancellationToken)
    {
        try
        {
            await _authApi.ConfirmEmailAsync(new ConfirmEmailRequest(model.UserId, model.Token), cancellationToken);
            TempData["SuccessMessage"] = "Your email address is confirmed.";
        }
        catch (ApiException ex) when (ex.IsBusinessRuleViolation)
        {
            TempData["ErrorMessage"] = "This link is not valid any more. Log in and ask for a new one on your profile page.";
        }

        return User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Profile")
            : RedirectToAction(nameof(Login));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private async Task SignInAsync(TokenResponse tokens, bool rememberMe)
    {
        var principal = ClaimsPrincipalFactory.Create(tokens.AccessToken);

        var properties = new AuthenticationProperties { IsPersistent = rememberMe };

        properties.StoreTokens(
        [
            new AuthenticationToken { Name = "access_token", Value = tokens.AccessToken },
            new AuthenticationToken { Name = "refresh_token", Value = tokens.RefreshToken },
            new AuthenticationToken
            {
                Name = "expires_at",
                Value = tokens.ExpireDate.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)
            }
        ]);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
    }
}