using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Interfaces
{
    public interface ITransactionsApi
    {
        Task<TransactionResponse> TransferAsync(TransferRequest request, Guid idempotencyKey, CancellationToken cancellationToken = default);
        Task<TransactionResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<PagedResponse<TransactionResponse>> GetMineAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    }
}
