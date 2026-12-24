using BankingSystem.Business.DTOs.AuditDTOs;
using BankingSystem.Business.PaginatedLists;
using BankingSystem.Core.Enums;

namespace BankingSystem.Business.Interfaces
{
    public interface IAuditService
    {
        // Only queues the entry: it is saved together with the change it describes, so neither can exist without the other.
        Task RecordAsync(AuditAction action, string targetUserId, string details, CancellationToken cancellationToken = default);

        Task<PagedResult<AuditEntryDto>> GetAllAsync(int page = 1, int pageSize = 20, string? userId = null, CancellationToken cancellationToken = default);
    }
}
