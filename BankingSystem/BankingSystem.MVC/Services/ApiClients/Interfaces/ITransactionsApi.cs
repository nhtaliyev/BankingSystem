using BankingSystem.MVC.Services.ApiClients.Models;

namespace BankingSystem.MVC.Services.ApiClients.Interfaces
{
    public interface ITransactionsApi
    {
        Task<TransactionResponse> TransferAsync(TransferRequest request, CancellationToken cancellationToken = default);
        Task<TransactionResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TransactionResponse>> GetMineAsync(CancellationToken cancellationToken = default);
    }
}
