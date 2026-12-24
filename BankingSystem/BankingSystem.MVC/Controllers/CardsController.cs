using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.Services.Http;
using BankingSystem.MVC.Services.Portfolio;
using BankingSystem.MVC.ViewModels.Cards;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace BankingSystem.MVC.Controllers;

public class CardsController : Controller
{
    private readonly ICardsApi _cardsApi;
    private readonly IAccountsApi _accountsApi;
    private readonly IPortfolioProvider _portfolioProvider;

    public CardsController(ICardsApi cardsApi, IAccountsApi accountsApi, IPortfolioProvider portfolioProvider)
    {
        _cardsApi = cardsApi;
        _accountsApi = accountsApi;
        _portfolioProvider = portfolioProvider;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var portfolio = await _portfolioProvider.LoadAsync(cancellationToken);

        return View(new CardsPageViewModel
        {
            Accounts = portfolio.Accounts
                .Select(account => new AccountCardsViewModel(
                    account.Id,
                    account.AccountNumber,
                    account.Currency,
                    portfolio.Cards
                        .Where(card => card.AccountId == account.Id)
                        .Select(card => card.ToViewModel(account))
                        .ToList()))
                .ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        return View(await LoadCardAsync(id, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Create(int accountId, CancellationToken cancellationToken)
    {
        try
        {
            var card = await _cardsApi.CreateAsync(new CreateCardRequest(accountId), cancellationToken);

            TempData["SuccessMessage"] = "Your new card has been issued.";
            return RedirectToAction(nameof(Details), new { id = card.Id });
        }
        catch (ApiException ex) when (ex.IsBusinessRuleViolation)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction("Details", "Accounts", new { id = accountId });
        }
    }

    [HttpPost]
    public Task<IActionResult> Freeze(int id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, () => _cardsApi.FreezeAsync(id, cancellationToken), "The card has been frozen.");

    [HttpPost]
    public Task<IActionResult> Unfreeze(int id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, () => _cardsApi.UnfreezeAsync(id, cancellationToken), "The card has been unfrozen.");

    [HttpPost]
    public Task<IActionResult> Close(int id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, () => _cardsApi.CloseAsync(id, cancellationToken), "The card has been closed.");

    [HttpPost]
    public async Task<IActionResult> Reveal(int id, CancellationToken cancellationToken)
    {
        var model = await LoadCardAsync(id, cancellationToken);

        try
        {
            var revealed = await _cardsApi.RevealAsync(id, cancellationToken);

            model.RevealedNumber = FormatCardNumber(revealed.CardNumber);

            Response.Headers.CacheControl = "no-store";
            Response.Headers.Pragma = "no-cache";

            return View(nameof(Details), model);
        }
        catch (ApiException ex) when (ex.IsBusinessRuleViolation || ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.BadGateway)
        {
            TempData["ErrorMessage"] = "The card number could not be retrieved. Please contact the bank.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // ───────────────────────────── Helpers ─────────────────────────────

    private async Task<CardViewModel> LoadCardAsync(int id, CancellationToken cancellationToken)
    {
        var card = await _cardsApi.GetByIdAsync(id, cancellationToken);
        var account = await _accountsApi.GetByIdAsync(card.AccountId, cancellationToken);
        return card.ToViewModel(account);
    }

    private async Task<IActionResult> ChangeStatusAsync(int id, Func<Task> apiCall, string successMessage)
    {
        try
        {
            await apiCall();
            TempData["SuccessMessage"] = successMessage;
        }
        catch (ApiException ex) when (ex.IsBusinessRuleViolation)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private static string FormatCardNumber(string number) =>
        string.Join(' ', Enumerable
            .Range(0, (number.Length + 3) / 4)
            .Select(i => number.Substring(i * 4, Math.Min(4, number.Length - i * 4))));
}
