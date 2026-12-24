using BankingSystem.MVC.Controllers;
using BankingSystem.MVC.Enums;
using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;
using BankingSystem.MVC.Services.Http;
using BankingSystem.MVC.Services.Portfolio;
using BankingSystem.MVC.ViewModels.Transactions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.Net;

namespace BankingSystem.Tests.Website
{
    // Which key the form sends decides whether a second Send is the same payment or a new one.
    public class TransferFormTests
    {
        private readonly FakeTransactionsApi _api = new();
        private readonly TransactionsController _controller;

        public TransferFormTests()
        {
            _controller = new TransactionsController(_api, new FakePortfolio())
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new NoTempData())
            };
        }

        private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

        private static TransferViewModel FilledForm() => new() { From = Endpoint(1), To = Endpoint(2), Amount = 10m };

        private static string Endpoint(int accountId) => new TransferEndpoint(EndpointKind.Account, accountId).ToValue();

        private async Task<TransferViewModel> SendAndGetFormBackAsync(TransferViewModel form)
        {
            var result = await _controller.Create(form, Cancellation);
            return Assert.IsType<TransferViewModel>(Assert.IsType<ViewResult>(result).Model);
        }

        [Fact]
        public async Task Every_opened_form_has_its_own_key()
        {
            var first = Assert.IsType<TransferViewModel>(Assert.IsType<ViewResult>(await _controller.Create(Cancellation)).Model);
            var second = Assert.IsType<TransferViewModel>(Assert.IsType<ViewResult>(await _controller.Create(Cancellation)).Model);

            Assert.NotEqual(Guid.Empty, first.TransferKey);
            Assert.NotEqual(first.TransferKey, second.TransferKey);
        }

        [Fact]
        public async Task The_forms_key_is_sent_to_the_api()
        {
            var form = FilledForm();

            Assert.IsType<RedirectToActionResult>(await _controller.Create(form, Cancellation));

            Assert.Equal([form.TransferKey], _api.Keys);
        }

        [Theory]
        [InlineData(HttpStatusCode.GatewayTimeout)]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        [InlineData(HttpStatusCode.Conflict)]
        public async Task The_key_stays_the_same_after_a_failure_so_sending_again_is_safe(HttpStatusCode status)
        {
            _api.Failure = new ApiException(status, "failed");
            var form = FilledForm();
            var key = form.TransferKey;

            var shownAgain = await SendAndGetFormBackAsync(form);

            Assert.Equal(key, shownAgain.TransferKey);
            Assert.False(_controller.ModelState.IsValid);
        }

        [Fact]
        public async Task A_key_that_was_already_used_for_another_transfer_is_replaced()
        {
            _api.Failure = new ApiException(HttpStatusCode.UnprocessableEntity, "failed", code: "idempotency_key_reused");
            var form = FilledForm();
            var key = form.TransferKey;

            var shownAgain = await SendAndGetFormBackAsync(form);

            Assert.NotEqual(key, shownAgain.TransferKey);
            Assert.NotEqual(Guid.Empty, shownAgain.TransferKey);
        }

        [Fact]
        public async Task A_form_without_a_key_is_not_sent()
        {
            var form = FilledForm();
            form.TransferKey = Guid.Empty;

            var shownAgain = await SendAndGetFormBackAsync(form);

            Assert.Empty(_api.Keys);
            Assert.NotEqual(Guid.Empty, shownAgain.TransferKey);
        }

        private sealed class FakeTransactionsApi : ITransactionsApi
        {
            public List<Guid> Keys { get; } = [];
            public ApiException? Failure { get; set; }

            public Task<TransactionResponse> TransferAsync(TransferRequest request, Guid idempotencyKey, CancellationToken cancellationToken = default)
            {
                Keys.Add(idempotencyKey);
                if (Failure is not null)
                    throw Failure;

                return Task.FromResult(new TransactionResponse(
                    1, request.FromAccountId, request.ToAccountId, null, null, request.Amount, request.Currency,
                    TransactionType.Transfer, TransactionStatus.Completed, request.Description, DateTime.UtcNow));
            }

            public Task<TransactionResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
                throw new NotSupportedException();

            public Task<PagedResponse<TransactionResponse>> GetMineAsync(int page, int pageSize, CancellationToken cancellationToken = default) =>
                throw new NotSupportedException();
        }

        private sealed class FakePortfolio : IPortfolioProvider
        {
            public Task<UserPortfolio> LoadAsync(CancellationToken cancellationToken = default) =>
                Task.FromResult(new UserPortfolio(
                    [
                        new AccountResponse(1, "0000000001", 100m, Currency.AZN, AccountStatus.Active, "user", 1),
                        new AccountResponse(2, "0000000002", 0m, Currency.AZN, AccountStatus.Active, "user", 1)
                    ],
                    []));
        }

        private sealed class NoTempData : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
            public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
        }
    }
}
