using BankingSystem.Business.DTOs.AuditDTOs;
using BankingSystem.Business.Exceptions;
using BankingSystem.Business.Interfaces;
using BankingSystem.Business.PaginatedLists;
using BankingSystem.Core.Enums;
using BankingSystem.Core.Models;
using BankingSystem.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BankingSystem.Business.Implementations
{
    public class AuditService : IAuditService
    {
        private const int DefaultPageSize = 20;

        private readonly IGenericRepository<AuditEntry> _auditRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<AuditService> _logger;

        public AuditService(
            IGenericRepository<AuditEntry> auditRepository,
            ICurrentUserService currentUser,
            TimeProvider timeProvider,
            ILogger<AuditService> logger)
        {
            _auditRepository = auditRepository;
            _currentUser = currentUser;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task RecordAsync(AuditAction action, string targetUserId, string details, CancellationToken cancellationToken = default)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            await _auditRepository.AddAsync(new AuditEntry
            {
                Action = action,
                ActorUserId = _currentUser.UserId,
                TargetUserId = targetUserId,
                Details = details,
                CreatedTime = now,
                UpdatedTime = now
            }, cancellationToken);
        }

        // Admin only:
        public async Task<PagedResult<AuditEntryDto>> GetAllAsync(
            int page = 1, int pageSize = DefaultPageSize, string? userId = null, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsAdmin)
            {
                _logger.LogWarning("Access denied: user {UserId} tried to read the audit log without the Admin role", _currentUser.UserId);
                throw new ForbiddenException("This action requires the Admin role.");
            }

            var query = _auditRepository.GetByExpression(asNoTracking: true);
            if (!string.IsNullOrWhiteSpace(userId))
                query = query.Where(e => e.TargetUserId == userId || e.ActorUserId == userId);

            var totalCount = await query.CountAsync(cancellationToken);
            pageSize = Paging.NormalizeSize(pageSize, DefaultPageSize);
            page = Paging.NormalizePage(page, pageSize, totalCount);

            var items = await query
                .OrderByDescending(e => e.CreatedTime)
                .ThenByDescending(e => e.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new AuditEntryDto(
                    e.Id,
                    e.Action.ToString(),
                    e.ActorUserId,
                    e.Actor.FullName,
                    e.TargetUserId,
                    e.Target.FullName,
                    e.Details,
                    e.CreatedTime))
                .ToListAsync(cancellationToken);

            return new PagedResult<AuditEntryDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }
    }
}
