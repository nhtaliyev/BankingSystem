using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Implementations
{
    public class TransactionsApi : ApiClientBase, ITransactionsApi
    {
        public TransactionsApi(HttpClient http) : base(http) { }

        public Task<TransactionResponse> TransferAsync(TransferRequest request, Guid idempotencyKey, CancellationToken cancellationToken = default) =>
            SendAsync<TransactionResponse>(HttpMethod.Post, "api/transactions/transfer", request, cancellationToken, idempotencyKey);

        public Task<TransactionResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            SendAsync<TransactionResponse>(HttpMethod.Get, $"api/transactions/{id}", cancellationToken: cancellationToken);

        public Task<PagedResponse<TransactionResponse>> GetMineAsync(int page, int pageSize, CancellationToken cancellationToken = default) =>
            SendAsync<PagedResponse<TransactionResponse>>(HttpMethod.Get, $"api/transactions?page={page}&pageSize={pageSize}", cancellationToken: cancellationToken);
    }
}
