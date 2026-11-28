using BankingSystem.MVC.Services.ApiClients.Interfaces;
using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Implementations
{
    public class TransactionsApi : ApiClientBase, ITransactionsApi
    {
        public TransactionsApi(HttpClient http) : base(http) { }

        public Task<TransactionResponse> TransferAsync(TransferRequest request, CancellationToken cancellationToken = default) =>
            SendAsync<TransactionResponse>(HttpMethod.Post, "api/transactions/transfer", request, cancellationToken);

        public Task<TransactionResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            SendAsync<TransactionResponse>(HttpMethod.Get, $"api/transactions/{id}", cancellationToken: cancellationToken);

        public async Task<IReadOnlyList<TransactionResponse>> GetMineAsync(CancellationToken cancellationToken = default) =>
            await SendAsync<List<TransactionResponse>>(HttpMethod.Get, "api/transactions", cancellationToken: cancellationToken);
    }
}
