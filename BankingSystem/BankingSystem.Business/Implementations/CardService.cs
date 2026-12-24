using BankingSystem.Business.PaginatedLists;
using AutoMapper;
using BankingSystem.Business.DTOs.CardDTOs;
using BankingSystem.Business.BankPolicies;
using BankingSystem.Business.Exceptions;
using BankingSystem.Business.ExternalServices.Interfaces;
using BankingSystem.Business.Interfaces;
using BankingSystem.Core.Enums;
using BankingSystem.Core.Models;
using BankingSystem.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Security.Cryptography;

namespace BankingSystem.Business.Implementations
{
    public class CardService : ICardService
    {
        private const int MaxCardNumberAttempts = 5;

        private readonly ICardRepository _cardRepository;
        private readonly IAccountRepository _accountRepository;
        private readonly ICardEncryptionService _cardEncryptionService;
        private readonly IGenericRepository<Transaction> _transactionRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuditService _audit;
        private readonly CardLimitOptions _cardLimits;
        private readonly TimeProvider _timeProvider;
        private readonly IMapper _mapper;
        private readonly ILogger<CardService> _logger;

        public CardService(
            ICardRepository cardRepository,
            IAccountRepository accountRepository,
            ICardEncryptionService cardEncryptionService,
            IGenericRepository<Transaction> transactionRepository,
            ICurrentUserService currentUser,
            IAuditService audit,
            IOptions<CardLimitOptions> cardLimitOptions,
            TimeProvider timeProvider,
            IMapper mapper,
            ILogger<CardService> logger)
        {
            _cardRepository = cardRepository;
            _accountRepository = accountRepository;
            _cardEncryptionService = cardEncryptionService;
            _transactionRepository = transactionRepository;
            _currentUser = currentUser;
            _audit = audit;
            _cardLimits = cardLimitOptions.Value;
            _timeProvider = timeProvider;
            _mapper = mapper;
            _logger = logger;
        }

        private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

        // ───────────────────────────── Create ─────────────────────────────

        public async Task<CardGetDto> CreateCardAsync(CardCreateDto dto, CancellationToken cancellationToken = default)
        {
            var ownerId = await _accountRepository
                .GetByExpression(asNoTracking: true, expression: a => a.Id == dto.AccountId)
                .Select(a => a.AppUserId)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw AccountNotFound(dto.AccountId);

            // Exclusive, so that simultaneous requests cannot all pass the limit check, or add a card to an account
            // that is being closed.
            return await _accountRepository.RunExclusiveForUserAsync(
                ownerId, () => IssueCardAsync(dto, cancellationToken), cancellationToken);
        }

        private async Task<CardGetDto> IssueCardAsync(CardCreateDto dto, CancellationToken cancellationToken)
        {
            var account = await _accountRepository.GetByIdAsync(dto.AccountId, cancellationToken)
                ?? throw AccountNotFound(dto.AccountId);

            EnsureCanAccessAccount(account);
            EnsureAccountIsActive(account);

            var utcNow = UtcNow;
            var activeCards = await _cardRepository
                .GetByExpression(asNoTracking: true, expression: c => c.AccountId == account.Id
                    && c.Status != CardStatus.Closed
                    && c.Status != CardStatus.Expired
                    && c.ExpiryDate > utcNow)
                .CountAsync(cancellationToken);

            if (activeCards >= BankLimits.MaxActiveCardsPerAccount)
                throw new BusinessValidationException(
                    $"An account can have at most {BankLimits.MaxActiveCardsPerAccount} active cards. Close a card you no longer use to issue a new one.");

            var (last4, hash, encrypted) = await GenerateUniqueCardNumberAsync(cancellationToken);
            var now = UtcNow;

            var card = _mapper.Map<Card>(dto);
            card.AccountId = account.Id;
            card.CardNumberLast4 = last4;
            card.CardNumberHash = hash;
            card.CardNumberEncrypted = encrypted;
            card.ExpiryDate = now.AddYears(4);
            card.Status = CardStatus.Active;
            card.Balance = 0m;
            card.DailyLimit = _cardLimits.DefaultDailyLimit;
            card.CreatedTime = now;
            card.UpdatedTime = now;

            await _cardRepository.AddAsync(card, cancellationToken);

            if (account.AppUserId != _currentUser.UserId)
                await _audit.RecordAsync(AuditAction.CardIssued, account.AppUserId,
                    $"Card ending {last4} on account {account.AccountNumber}", cancellationToken);

            await _cardRepository.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Card {CardId} (ending {Last4}) created for account {AccountId} with daily limit {DailyLimit}",
                card.Id, card.CardNumberLast4, card.AccountId, card.DailyLimit);

            return ToDto(card);
        }

        // ────────────────────────────── Read ──────────────────────────────

        // admin only:
        public async Task<PagedResult<CardAdminListDto>> GetAllAsync(
            int page = 1, int pageSize = 10, CardStatus? status = null, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsAdmin)
            {
                _logger.LogWarning("Access denied: user {UserId} tried to list all cards without the Admin role", _currentUser.UserId);
                throw new ForbiddenException("This action requires the Admin role.");
            }

            var now = UtcNow;

            // Same rule as EffectiveStatus, in a form the database can run.
            var query = _cardRepository.GetByExpression(asNoTracking: true);
            query = status switch
            {
                null => query,
                CardStatus.Expired => query.Where(c => c.Status == CardStatus.Expired
                    || ((c.Status == CardStatus.Active || c.Status == CardStatus.Frozen) && c.ExpiryDate <= now)),
                CardStatus.Active or CardStatus.Frozen => query.Where(c => c.Status == status.Value && c.ExpiryDate > now),
                _ => query.Where(c => c.Status == status.Value)
            };

            var totalCount = await query.CountAsync(cancellationToken);
            pageSize = Paging.NormalizeSize(pageSize, defaultSize: 10);
            page = Paging.NormalizePage(page, pageSize, totalCount);

            var items = await query
                .OrderByDescending(c => c.CreatedTime)
                .ThenByDescending(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CardAdminListDto(
                    c.Id,
                    c.CardNumberLast4,
                    c.ExpiryDate,
                    (c.Status == CardStatus.Active || c.Status == CardStatus.Frozen) && c.ExpiryDate <= now
                        ? CardStatus.Expired
                        : c.Status,
                    c.Balance,
                    c.DailyLimit,
                    c.RowVersion,
                    c.AccountId,
                    c.Account.AccountNumber,
                    c.Account.Currency,
                    c.Account.AppUserId,
                    c.Account.User.FullName))
                .ToListAsync(cancellationToken);

            return new PagedResult<CardAdminListDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<CardGetDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var card = await LoadCardAsync(id, track: false, allowAdmin: true, cancellationToken);
            return ToDto(card);
        }

        public async Task<ICollection<CardGetDto>> GetByAccountIdAsync(int accountId, CancellationToken cancellationToken = default)
        {
            var account = await _accountRepository.GetByIdAsync(accountId, cancellationToken)
                ?? throw AccountNotFound(accountId);

            EnsureCanAccessAccount(account);

            var cards = await _cardRepository
                .GetByExpression(asNoTracking: true, expression: c => c.AccountId == accountId)
                .OrderBy(c => c.Id)
                .ToListAsync(cancellationToken);

            return cards.Select(ToDto).ToList();
        }

        public async Task<ICollection<CardGetDto>> GetMineAsync(CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.UserId;

            var cards = await _cardRepository
                .GetByExpression(asNoTracking: true, expression: c => c.Account.AppUserId == userId)
                .OrderBy(c => c.AccountId)
                .ThenBy(c => c.Id)
                .ToListAsync(cancellationToken);

            return cards.Select(ToDto).ToList();
        }

        // ───────────────────────────── Update ─────────────────────────────

        // admin only: 
        public async Task UpdateCardAsync(int id, CardEditDto dto, CancellationToken cancellationToken = default)
        {
            EnsureAdmin("change the daily limit of", id);

            var card = await LoadCardAsync(id, track: true, allowAdmin: true, cancellationToken);

            EnsureNotClosed(card);

            if (IsExpired(card))
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is expired and cannot be modified.");

            var oldLimit = card.DailyLimit;

            card.DailyLimit = dto.DailyLimit;
            card.UpdatedTime = UtcNow;

            await _audit.RecordAsync(AuditAction.CardLimitChanged, card.Account.AppUserId,
                $"Card ending {card.CardNumberLast4}: daily limit {Money(oldLimit)} to {Money(card.DailyLimit)}", cancellationToken);

            _cardRepository.SetOriginalRowVersion(card, dto.RowVersion);
            await SaveAsync(id, cancellationToken);

            _logger.LogInformation(
                "Card {CardId} daily limit changed from {OldLimit} to {NewLimit}",
                id, oldLimit, card.DailyLimit);
        }

        // ──────────────────────── Status transitions ────────────────────────

        public async Task FreezeCardAsync(int id, CancellationToken cancellationToken = default)
        {
            var card = await LoadCardAsync(id, track: true, allowAdmin: true, cancellationToken);

            EnsureNotClosed(card);

            if (card.Status == CardStatus.Blocked)
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is blocked and must be unblocked before it can be frozen.");

            if (IsExpired(card))
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is expired and cannot be frozen.");

            if (card.Status == CardStatus.Frozen)
                throw new ConflictException($"Card ending {card.CardNumberLast4} is already frozen.");

            await ChangeStatusAsync(card, CardStatus.Frozen, cancellationToken);
        }

        public async Task UnfreezeCardAsync(int id, CancellationToken cancellationToken = default)
        {
            var card = await LoadCardAsync(id, track: true, allowAdmin: true, cancellationToken);

            EnsureNotClosed(card);

            if (card.Status != CardStatus.Frozen)
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is not frozen (current status: {card.Status}).");

            if (IsExpired(card))
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is expired and cannot be unfrozen.");

            await ChangeStatusAsync(card, CardStatus.Active, cancellationToken);
        }

        public async Task BlockCardAsync(int id, CancellationToken cancellationToken = default)
        {
            EnsureAdmin("block", id);

            var card = await LoadCardAsync(id, track: true, allowAdmin: true, cancellationToken);

            EnsureNotClosed(card);

            if (IsExpired(card))
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is expired and cannot be blocked.");

            if (card.Status == CardStatus.Blocked)
                throw new ConflictException($"Card ending {card.CardNumberLast4} is already blocked.");

            await ChangeStatusAsync(card, CardStatus.Blocked, cancellationToken);
        }

        public async Task UnblockCardAsync(int id, CancellationToken cancellationToken = default)
        {
            EnsureAdmin("unblock", id);

            var card = await LoadCardAsync(id, track: true, allowAdmin: true, cancellationToken);

            EnsureNotClosed(card);

            if (card.Status != CardStatus.Blocked)
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is not blocked (current status: {card.Status}).");

            await ChangeStatusAsync(card, CardStatus.Active, cancellationToken);
        }

        public async Task CloseCardAsync(int id, CancellationToken cancellationToken = default)
        {
            var card = await LoadCardAsync(id, track: true, allowAdmin: true, cancellationToken);

            if (card.Status == CardStatus.Closed)
                throw new ConflictException($"Card ending {card.CardNumberLast4} is already closed.");

            if (card.Status == CardStatus.Blocked && !_currentUser.IsAdmin)
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is blocked by the bank and cannot be closed.");

            if (card.Balance != 0m)
            {
                // An expired card can no longer send money, so closing it is the only way to get its balance back.
                if (!IsExpired(card))
                    throw new BusinessValidationException("Card must have a zero balance before it can be closed.");

                await ReturnBalanceToAccountAsync(card, cancellationToken);
            }

            await ChangeStatusAsync(card, CardStatus.Closed, cancellationToken);
        }

        // ───────────────────────── Reveal card number ─────────────────────────

        public async Task<CardNumberRevealDto> RevealCardNumberAsync(int id, CancellationToken cancellationToken = default)
        {
            var card = await LoadCardAsync(id, track: false, allowAdmin: false, cancellationToken);

            if (card.Status is CardStatus.Closed or CardStatus.Blocked || IsExpired(card))
                throw new BusinessValidationException("The card number cannot be revealed because the card is closed, blocked or expired.");

            string cardNumber;
            try
            {
                cardNumber = _cardEncryptionService.Decrypt(card.CardNumberEncrypted);
            }
            catch (CryptographicException ex)
            {
                _logger.LogError(ex,
                    "Failed to decrypt card number for card {CardId}. Possible data corruption, tampering, or wrong encryption key",
                    id);

                throw new ExternalServiceException("The card number could not be retrieved.");
            }

            _logger.LogInformation(
                "Full card number revealed for card {CardId} by user {UserId}",
                id, _currentUser.UserId);

            return new CardNumberRevealDto(cardNumber);
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        private async Task<Card> LoadCardAsync(int id, bool track, bool allowAdmin, CancellationToken cancellationToken)
        {
            var card = await _cardRepository
                .GetByExpression(!track, c => c.Id == id, c => c.Account)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw CardNotFound(id);

            if (!CanAccess(card.Account, allowAdmin))
            {
                _logger.LogWarning(
                    "Access denied: user {UserId} tried to access card {CardId} that belongs to another user",
                    _currentUser.UserId, id);

                throw CardNotFound(id);
            }

            return card;
        }

        private void EnsureCanAccessAccount(Core.Models.Account account)
        {
            if (CanAccess(account, allowAdmin: true))
                return;

            _logger.LogWarning(
                "Access denied: user {UserId} tried to access account {AccountId} that belongs to another user",
                _currentUser.UserId, account.Id);

            throw AccountNotFound(account.Id);
        }

        private bool CanAccess(Core.Models.Account account, bool allowAdmin)
        {
            return (allowAdmin && _currentUser.IsAdmin)
                   || account.AppUserId == _currentUser.UserId;
        }

        private void EnsureAdmin(string action, int cardId)
        {
            if (_currentUser.IsAdmin)
                return;

            _logger.LogWarning(
                "Access denied: user {UserId} tried to {Action} card {CardId} without the Admin role",
                _currentUser.UserId, action, cardId);

            throw new ForbiddenException("This action requires the Admin role.");
        }

        private static void EnsureAccountIsActive(Core.Models.Account account)
        {
            if (account.Status != AccountStatus.Active)
                throw new BusinessValidationException(
                    $"Cards can only be issued for active accounts (account '{account.Id}' status: {account.Status}).");
        }

        private static void EnsureNotClosed(Card card)
        {
            if (card.Status == CardStatus.Closed)
                throw new BusinessValidationException($"Card ending {card.CardNumberLast4} is closed and cannot be modified.");
        }

        private async Task ReturnBalanceToAccountAsync(Card card, CancellationToken cancellationToken)
        {
            var account = card.Account;
            if (account.Status != AccountStatus.Active)
                throw new BusinessValidationException(
                    $"The remaining balance of this card goes back to account {account.AccountNumber}, which must be active first (current status: {account.Status}).");

            var now = UtcNow;
            var amount = card.Balance;

            card.Balance = 0m;
            account.Balance += amount;
            account.UpdatedTime = now;

            await _transactionRepository.AddAsync(new Transaction
            {
                FromCardId = card.Id,
                ToAccountId = account.Id,
                Amount = amount,
                Currency = account.Currency,
                Type = TransactionType.Transfer,
                Status = TransactionStatus.Completed,
                Description = "Balance of an expired card",
                CreatedTime = now,
                UpdatedTime = now
            }, cancellationToken);

            _logger.LogInformation(
                "Returning {Amount} {Currency} from expired card {CardId} to account {AccountId}",
                amount, account.Currency, card.Id, account.Id);
        }

        private CardGetDto ToDto(Card card) =>
            _mapper.Map<CardGetDto>(card) with { Status = EffectiveStatus(card) };

        // Expiry is a matter of time, so nothing updates the stored status when a card's date passes.
        private CardStatus EffectiveStatus(Card card) =>
            card.Status is CardStatus.Active or CardStatus.Frozen && IsExpired(card) ? CardStatus.Expired : card.Status;

        private static string Money(decimal amount) => amount.ToString("N2", CultureInfo.InvariantCulture);

        private bool IsExpired(Card card)
        {
            return card.Status == CardStatus.Expired || card.ExpiryDate <= UtcNow;
        }

        private async Task ChangeStatusAsync(Card card, CardStatus newStatus, CancellationToken cancellationToken)
        {
            var oldStatus = card.Status;

            card.Status = newStatus;
            card.UpdatedTime = UtcNow;

            var ownerId = card.Account.AppUserId;
            if (ownerId != _currentUser.UserId || newStatus == CardStatus.Blocked || oldStatus == CardStatus.Blocked)
            {
                var action = newStatus == CardStatus.Blocked ? AuditAction.CardBlocked
                    : oldStatus == CardStatus.Blocked && newStatus == CardStatus.Active ? AuditAction.CardUnblocked
                    : AuditAction.CardStatusChanged;

                await _audit.RecordAsync(action, ownerId,
                    $"Card ending {card.CardNumberLast4}: {oldStatus} to {newStatus}", cancellationToken);
            }

            await SaveAsync(card.Id, cancellationToken);

            _logger.LogInformation(
                "Card {CardId} status changed from {OldStatus} to {NewStatus}",
                card.Id, oldStatus, newStatus);
        }

        private async Task SaveAsync(int cardId, CancellationToken cancellationToken)
        {
            try
            {
                await _cardRepository.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning("Concurrency conflict while saving card {CardId}", cardId);
                throw new ConflictException($"This card was modified by another request. Reload and try again.");
            }
        }

        private async Task<(string Last4, string Hash, string Encrypted)> GenerateUniqueCardNumberAsync(CancellationToken cancellationToken)
        {
            for (var attempt = 1; attempt <= MaxCardNumberAttempts; attempt++)
            {
                var generated = _cardEncryptionService.GenerateCardNumber();

                var exists = await _cardRepository
                    .GetByExpression(asNoTracking: true, expression: c => c.CardNumberHash == generated.Hash)
                    .AnyAsync(cancellationToken);

                if (!exists)
                    return generated;

                _logger.LogWarning("Generated card number collided with an existing card (attempt {Attempt})", attempt);
            }

            throw new InvalidOperationException("Could not generate a unique card number.");
        }

        private static NotFoundException CardNotFound(int id) =>
            new("Card was not found.");

        private static NotFoundException AccountNotFound(int id) =>
            new("Account was not found.");
    }
}