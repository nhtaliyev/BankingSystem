using BankingSystem.MVC.Mapping;
using BankingSystem.MVC.PaginatedLists;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.Services.Http;
using BankingSystem.MVC.Services.Portfolio;
using BankingSystem.MVC.ViewModels.Transactions;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.MVC.Controllers
{
    public class TransactionsController : Controller
    {
        private readonly ITransactionsApi _transactionsApi;
        private readonly IPortfolioProvider _portfolioProvider;

        public TransactionsController(ITransactionsApi transactionsApi, IPortfolioProvider portfolioProvider)
        {
            _transactionsApi = transactionsApi;
            _portfolioProvider = portfolioProvider;
        }

        private const int PageSize = 10;

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, CancellationToken cancellationToken = default)
        {
            if (page < 1)
                page = 1;

            var transactions = await _transactionsApi.GetMineAsync(page, PageSize, cancellationToken);
            var portfolio = await _portfolioProvider.LoadAsync(cancellationToken);

            return View(transactions.ToPagedResult(t => t.ToViewModel(portfolio)));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
        {
            var transaction = await _transactionsApi.GetByIdAsync(id, cancellationToken);
            var portfolio = await _portfolioProvider.LoadAsync(cancellationToken);

            return View(transaction.ToViewModel(portfolio));
        }

        // "from" preselects the source ("A:12" or "C:7"), for the Send money buttons on an account or card page.
        // A value that is not one of the customer's usable accounts or cards selects nothing.
        [HttpGet]
        public async Task<IActionResult> Create(CancellationToken cancellationToken, string? from = null)
        {
            var portfolio = await _portfolioProvider.LoadAsync(cancellationToken);

            var model = new TransferViewModel();
            PopulateOptions(model, portfolio);

            // The query value is also in ModelState, which the form would show in preference to the model.
            ModelState.Clear();
            model.From = model.Endpoints.FirstOrDefault(e => e.Value == from)?.Value;

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(TransferViewModel model, CancellationToken cancellationToken)
        {
            var portfolio = await _portfolioProvider.LoadAsync(cancellationToken);

            var mode = model.DestinationMode;
            var byTypedNumber = mode != TransferDestination.Own;

            var hasSource = TransferEndpoint.TryParse(model.From, out var source) && portfolio.Owns(source);
            if (!hasSource)
                ModelState.AddModelError(nameof(model.From), "Choose a valid source.");

            var destination = default(TransferEndpoint);
            if (!byTypedNumber)
            {
                var hasDestination = TransferEndpoint.TryParse(model.To, out destination) && portfolio.Owns(destination);
                if (!hasDestination)
                    ModelState.AddModelError(nameof(model.To), "Choose a valid destination.");
                else if (hasSource && source == destination)
                    ModelState.AddModelError(nameof(model.To), "Source and destination cannot be the same.");
            }

            if (model.TransferKey == Guid.Empty)
            {
                RenewTransferKey(model);
                ModelState.AddModelError(string.Empty, "This form has expired. Check the details and press Send again.");
            }

            if (!ModelState.IsValid)
                return Redisplay(model, portfolio);

            string? cardNumber = null;
            string? accountNumber = null;
            if (mode == TransferDestination.CardNumber)
                CardNumberInput.TryParse(model.ToCardNumber, out cardNumber);
            else if (mode == TransferDestination.AccountNumber)
                AccountNumberInput.TryParse(model.ToAccountNumber, out accountNumber);

            var request = new TransferRequest(
                FromAccountId: source.Kind == EndpointKind.Account ? source.Id : null,
                ToAccountId: !byTypedNumber && destination.Kind == EndpointKind.Account ? destination.Id : null,
                FromCardId: source.Kind == EndpointKind.Card ? source.Id : null,
                ToCardId: !byTypedNumber && destination.Kind == EndpointKind.Card ? destination.Id : null,
                Amount: model.Amount!.Value,
                Currency: portfolio.CurrencyOf(source)!.Value,
                Description: string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                ToCardNumber: cardNumber,
                ToAccountNumber: accountNumber);

            try
            {
                var transaction = await _transactionsApi.TransferAsync(request, model.TransferKey, cancellationToken);

                TempData["SuccessMessage"] = "Transfer completed.";
                return RedirectToAction(nameof(Details), new { id = transaction.Id });
            }
            catch (ApiException ex) when (ex.IsIdempotencyKeyReused)
            {
                RenewTransferKey(model);
                ModelState.AddModelError(string.Empty,
                    "An earlier transfer from this form already went through. Check your transactions first. To send this one as well, press Send again.");
                return Redisplay(model, portfolio);
            }
            catch (ApiException ex) when (ex.IsOutcomeUnknown)
            {
                ModelState.AddModelError(string.Empty,
                    "We could not confirm whether your transfer went through. Press Send again to check: with the same details, the money is sent only once.");
                return Redisplay(model, portfolio);
            }
            catch (ApiException ex) when (ex.IsBusinessRuleViolation)
            {
                ModelState.AddApiErrors(ex);
                return Redisplay(model, portfolio);
            }
            catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                ModelState.AddModelError(string.Empty, "Too many transfer attempts. Please wait a minute and try again.");
                return Redisplay(model, portfolio);
            }
        }

        // The tag helpers prefer the posted value over the model, so the posted key has to go.
        private void RenewTransferKey(TransferViewModel model)
        {
            model.TransferKey = Guid.NewGuid();
            ModelState.Remove(nameof(model.TransferKey));
        }

        private IActionResult Redisplay(TransferViewModel model, UserPortfolio portfolio)
        {
            PopulateOptions(model, portfolio);
            return View(model);
        }

        private static void PopulateOptions(TransferViewModel model, UserPortfolio portfolio)
        {
            var now = DateTime.UtcNow;

            model.Endpoints = portfolio.UsableAccounts()
                .Select(a => new TransferEndpointOption(
                    new TransferEndpoint(EndpointKind.Account, a.Id).ToValue(),
                    portfolio.AccountLabel(a),
                    a.Currency,
                    a.Balance))
                .Concat(portfolio.UsableCards(now)
                    .Select(c =>
                    {
                        var endpoint = new TransferEndpoint(EndpointKind.Card, c.Id);
                        return new TransferEndpointOption(
                            endpoint.ToValue(), portfolio.CardLabel(c), portfolio.CurrencyOf(endpoint)!.Value, c.Balance);
                    }))
                .ToList();
        }
    }
}
