using BankingSystem.Core.Enums;
using BankingSystem.Business.PaginatedLists;
using BankingSystem.Business.DTOs.TransactionDTOs;

namespace BankingSystem.Business.Interfaces
{
    public interface ITransactionService
    {
        Task<TransactionGetDto> TransferAsync(string appUserId, TransactionCreateDto dto, string? idempotencyKey = null, CancellationToken ct = default);
        Task<TransactionGetDto> DepositAsync(DepositDto dto, string? idempotencyKey = null, CancellationToken ct = default);
        Task<TransactionGetDto> WithdrawAsync(WithdrawalDto dto, string? idempotencyKey = null, CancellationToken ct = default);
        Task<PagedResult<TransactionAdminListDto>> GetAllAsync(int page = 1, int pageSize = 10, TransactionType? type = null, TransactionStatus? status = null, CancellationToken ct = default);
        Task<TransactionGetDto> GetByIdAsync(string appUserId, int transactionId, CancellationToken ct = default);
        Task<PagedResult<TransactionGetDto>> GetMyTransactionsAsync(string appUserId, int page = 1, int pageSize = 10, CancellationToken ct = default);
    }
}
