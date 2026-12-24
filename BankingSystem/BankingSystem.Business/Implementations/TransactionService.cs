using BankingSystem.Business.PaginatedLists;
using AutoMapper;
using BankingSystem.Business.DTOs.TransactionDTOs;
using BankingSystem.Business.Exceptions;
using BankingSystem.Business.ExternalServices.Interfaces;
using BankingSystem.Business.Helpers;
using BankingSystem.Business.Interfaces;
using BankingSystem.Core.Enums;
using BankingSystem.Core.Models;
using BankingSystem.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Linq.Expressions;

namespace BankingSystem.Business.Implementations
{
    public class TransactionService : ITransactionService
    {
        private const int MoneyDecimals = 2;
        private const int MaxIdempotencyKeyLength = 64;

        private readonly IGenericRepository<Transaction> _transactionRepository;
        private readonly IGenericRepository<Account> _accountRepository;
        private readonly IGenericRepository<Card> _cardRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly ICardEncryptionService _cardEncryption;
        private readonly IAuditService _audit;
        private readonly TimeProvider _timeProvider;
        private readonly IMapper _mapper;
        private readonly ILogger<TransactionService> _logger;

        public TransactionService(
            IGenericRepository<Transaction> transactionRepository,
            IGenericRepository<Account> accountRepository,
            IGenericRepository<Card> cardRepository,
            ICurrentUserService currentUser,
            ICardEncryptionService cardEncryption,
            IAuditService audit,
            TimeProvider timeProvider,
            IMapper mapper,
            ILogger<TransactionService> logger)
        {
            _transactionRepository = transactionRepository;
            _accountRepository = accountRepository;
            _cardRepository = cardRepository;
            _currentUser = currentUser;
            _cardEncryption = cardEncryption;
            _audit = audit;
            _timeProvider = timeProvider;
            _mapper = mapper;
            _logger = logger;
        }

        private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

        public async Task<TransactionGetDto> TransferAsync(
            string appUserId, TransactionCreateDto dto, string? idempotencyKey = null, CancellationToken cancellationToken = default)
        {
            EnsureCaller(appUserId);
            EnsureValidKey(idempotencyKey);

            if (dto.Amount <= 0)
                throw new BadRequestException("Amount must be greater than zero.");
            if (decimal.Round(dto.Amount, MoneyDecimals) != dto.Amount)
                throw new BadRequestException($"Amount can have at most {MoneyDecimals} decimal places.");
            if (!string.IsNullOrWhiteSpace(dto.ToCardNumber) || !string.IsNullOrWhiteSpace(dto.ToAccountNumber))
                dto = await ResolveTypedDestinationAsync(appUserId, dto, cancellationToken);

            if ((dto.FromAccountId is null) == (dto.FromCardId is null))
                throw new BadRequestException("Specify exactly one source: an account or a card.");
            if ((dto.ToAccountId is null) == (dto.ToCardId is null))
                throw new BadRequestException("Specify exactly one destination: an account, a card, a card number or an account number.");
            if ((dto.FromAccountId.HasValue && dto.FromAccountId == dto.ToAccountId) ||
                (dto.FromCardId.HasValue && dto.FromCardId == dto.ToCardId))
                throw new InvalidTransactionException("Source and destination cannot be the same.");

            var transaction = await ExecuteOnceAsync(
                appUserId,
                idempotencyKey,
                isSameRequest: t => t.Type == TransactionType.Transfer
                                 && t.FromAccountId == dto.FromAccountId
                                 && t.FromCardId == dto.FromCardId
                                 && t.ToAccountId == dto.ToAccountId
                                 && t.ToCardId == dto.ToCardId
                                 && t.Amount == dto.Amount
                                 && t.Currency == dto.Currency
                                 && t.Description == dto.Description,
                execute: () => ExecuteTransferAsync(appUserId, dto, idempotencyKey, cancellationToken),
                cancellationToken);

            return _mapper.Map<TransactionGetDto>(transaction);
        }

        private async Task<Transaction> ExecuteTransferAsync(
            string appUserId, TransactionCreateDto dto, string? idempotencyKey, CancellationToken cancellationToken)
        {
            var source = await LoadSideAsync(dto.FromAccountId, dto.FromCardId, "Source", cancellationToken);
            if (source.OwnerId != appUserId)
            {
                _logger.LogWarning(
                    "Access denied: user {UserId} tried to transfer from account {FromAccountId} / card {FromCardId} that belongs to another user",
                    appUserId, dto.FromAccountId, dto.FromCardId);

                throw new NotFoundException("Source account or card was not found.");
            }

            var destination = await LoadSideAsync(dto.ToAccountId, dto.ToCardId, "Destination", cancellationToken);

            var now = UtcNow;

            var sourceProblem = FindProblem(source, "Source", now);
            if (sourceProblem is not null)
            {
                _logger.LogWarning("Transfer rejected for user {UserId}: {Reason}", appUserId, sourceProblem.Message);
                throw sourceProblem;
            }

            var destinationProblem = FindProblem(destination, "Destination", now);
            if (destinationProblem is not null)
            {
                _logger.LogWarning("Transfer rejected for user {UserId}: {Reason}", appUserId, destinationProblem.Message);
                throw new InvalidTransactionException("The destination cannot receive this transfer.");
            }

            if (dto.Currency != source.Currency)
                throw new CurrencyMismatchException("Currency does not match the source.");
            if (source.Currency != destination.Currency)
                throw new CurrencyMismatchException("Source and destination currencies differ.");

            if (source.Balance < dto.Amount)
            {
                _logger.LogWarning(
                    "Transfer rejected for user {UserId}: insufficient funds for {Amount} {Currency} from account {FromAccountId} / card {FromCardId}",
                    appUserId, dto.Amount, source.Currency, dto.FromAccountId, dto.FromCardId);

                throw new InsufficientFundsException("Insufficient funds.");
            }

            if (source.Card is not null)
                await EnsureDailyLimitAsync(appUserId, source.Card, dto.Amount, now, cancellationToken);

            source.Debit(dto.Amount, now);
            destination.Credit(dto.Amount, now);

            var transaction = new Transaction
            {
                FromAccountId = dto.FromAccountId,
                FromCardId = dto.FromCardId,
                ToAccountId = dto.ToAccountId,
                ToCardId = dto.ToCardId,
                Amount = dto.Amount,
                Currency = source.Currency,
                Type = TransactionType.Transfer,
                Status = TransactionStatus.Completed,
                Description = dto.Description,
                InitiatedByUserId = appUserId,
                IdempotencyKey = idempotencyKey,
                CreatedTime = now,
                UpdatedTime = now
            };

            await _transactionRepository.AddAsync(transaction, cancellationToken);

            try
            {
                await _transactionRepository.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning(
                    "Concurrency conflict while transferring {Amount} {Currency} for user {UserId} (from account {FromAccountId} / card {FromCardId}, to account {ToAccountId} / card {ToCardId})",
                    dto.Amount, source.Currency, appUserId, dto.FromAccountId, dto.FromCardId, dto.ToAccountId, dto.ToCardId);

                throw new ConflictException("The balance changed while processing. Please retry.");
            }

            _logger.LogInformation(
                "Transfer {TransactionId} completed: {Amount} {Currency} from account {FromAccountId} / card {FromCardId} to account {ToAccountId} / card {ToCardId} by user {UserId}",
                transaction.Id, transaction.Amount, transaction.Currency,
                dto.FromAccountId, dto.FromCardId, dto.ToAccountId, dto.ToCardId, appUserId);

            return transaction;
        }

        private async Task<TransactionCreateDto> ResolveTypedDestinationAsync(
            string appUserId, TransactionCreateDto dto, CancellationToken cancellationToken)
        {
            var hasCardNumber = !string.IsNullOrWhiteSpace(dto.ToCardNumber);
            var hasAccountNumber = !string.IsNullOrWhiteSpace(dto.ToAccountNumber);

            if (dto.ToAccountId.HasValue || dto.ToCardId.HasValue || (hasCardNumber && hasAccountNumber))
                throw new BadRequestException("Specify exactly one destination: an account, a card, a card number or an account number.");

            if (hasCardNumber)
            {
                if (!CardNumberFormat.TryNormalize(dto.ToCardNumber, out var digits) || !CardNumberFormat.IsLuhnValid(digits))
                    throw new BadRequestException("Enter a valid card number.");

                var hash = _cardEncryption.ComputeHash(digits);

                var cardId = await _cardRepository
                    .GetByExpression(asNoTracking: true, expression: c => c.CardNumberHash == hash)
                    .Select(c => (int?)c.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (cardId is null)
                {
                    _logger.LogWarning("Transfer rejected for user {UserId}: unknown destination card number", appUserId);
                    throw new InvalidTransactionException("The destination cannot receive this transfer.");
                }

                return dto with { ToCardId = cardId, ToCardNumber = null };
            }

            if (!AccountNumberFormat.TryNormalize(dto.ToAccountNumber, out var accountNumber))
                throw new BadRequestException("Enter a valid account number.");

            var accountId = await _accountRepository
                .GetByExpression(asNoTracking: true, expression: a => a.AccountNumber == accountNumber)
                .Select(a => (int?)a.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (accountId is null)
            {
                _logger.LogWarning("Transfer rejected for user {UserId}: unknown destination account number", appUserId);
                throw new InvalidTransactionException("The destination cannot receive this transfer.");
            }

            return dto with { ToAccountId = accountId, ToAccountNumber = null };
        }

        // Admin only:
        public async Task<TransactionGetDto> DepositAsync(
            DepositDto dto, string? idempotencyKey = null, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsAdmin)
            {
                _logger.LogWarning(
                    "Access denied: user {UserId} tried to make a deposit without the Admin role",
                    _currentUser.UserId);

                throw new ForbiddenException("This action requires the Admin role.");
            }

            EnsureValidKey(idempotencyKey);

            if (dto.Amount <= 0)
                throw new BadRequestException("Amount must be greater than zero.");
            if (decimal.Round(dto.Amount, MoneyDecimals) != dto.Amount)
                throw new BadRequestException($"Amount can have at most {MoneyDecimals} decimal places.");

            var transaction = await ExecuteOnceAsync(
                _currentUser.UserId,
                idempotencyKey,
                isSameRequest: t => t.Type == TransactionType.Deposit
                                 && t.ToAccountId == dto.AccountId
                                 && t.Amount == dto.Amount
                                 && t.Description == dto.Description,
                execute: () => ExecuteDepositAsync(dto, idempotencyKey, cancellationToken),
                cancellationToken);

            return _mapper.Map<TransactionGetDto>(transaction);
        }

        private async Task<Transaction> ExecuteDepositAsync(
            DepositDto dto, string? idempotencyKey, CancellationToken cancellationToken)
        {
            var account = await _accountRepository.GetByIdAsync(dto.AccountId, cancellationToken)
                ?? throw new NotFoundException("Account was not found.");

            var now = UtcNow;
            var side = new TransferSide { Account = account };

            var problem = FindProblem(side, "Account", now);
            if (problem is not null)
                throw problem;

            side.Credit(dto.Amount, now);

            var transaction = new Transaction
            {
                ToAccountId = account.Id,
                Amount = dto.Amount,
                Currency = account.Currency,
                Type = TransactionType.Deposit,
                Status = TransactionStatus.Completed,
                Description = dto.Description,
                InitiatedByUserId = _currentUser.UserId,
                IdempotencyKey = idempotencyKey,
                CreatedTime = now,
                UpdatedTime = now
            };

            await _transactionRepository.AddAsync(transaction, cancellationToken);
            await RecordCashMovementAsync(AuditAction.Deposit, account, dto.Amount, "to", cancellationToken);

            try
            {
                await _transactionRepository.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning(
                    "Concurrency conflict while depositing {Amount} {Currency} into account {AccountId} (admin {AdminId})",
                    dto.Amount, account.Currency, account.Id, _currentUser.UserId);

                throw new ConflictException("The balance changed while processing. Please retry.");
            }

            _logger.LogInformation(
                "Deposit {TransactionId} completed: {Amount} {Currency} into account {AccountId} by admin {AdminId}",
                transaction.Id, transaction.Amount, transaction.Currency, account.Id, _currentUser.UserId);

            return transaction;
        }

        // Admin only:
        public async Task<TransactionGetDto> WithdrawAsync(
            WithdrawalDto dto, string? idempotencyKey = null, CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsAdmin)
            {
                _logger.LogWarning(
                    "Access denied: user {UserId} tried to make a withdrawal without the Admin role",
                    _currentUser.UserId);

                throw new ForbiddenException("This action requires the Admin role.");
            }

            EnsureValidKey(idempotencyKey);

            if (dto.Amount <= 0)
                throw new BadRequestException("Amount must be greater than zero.");
            if (decimal.Round(dto.Amount, MoneyDecimals) != dto.Amount)
                throw new BadRequestException($"Amount can have at most {MoneyDecimals} decimal places.");

            var transaction = await ExecuteOnceAsync(
                _currentUser.UserId,
                idempotencyKey,
                isSameRequest: t => t.Type == TransactionType.Withdrawal
                                 && t.FromAccountId == dto.AccountId
                                 && t.Amount == dto.Amount
                                 && t.Description == dto.Description,
                execute: () => ExecuteWithdrawalAsync(dto, idempotencyKey, cancellationToken),
                cancellationToken);

            return _mapper.Map<TransactionGetDto>(transaction);
        }

        private async Task<Transaction> ExecuteWithdrawalAsync(
            WithdrawalDto dto, string? idempotencyKey, CancellationToken cancellationToken)
        {
            var account = await _accountRepository.GetByIdAsync(dto.AccountId, cancellationToken)
                ?? throw new NotFoundException("Account was not found.");

            var now = UtcNow;
            var side = new TransferSide { Account = account };

            var problem = FindProblem(side, "Account", now);
            if (problem is not null)
                throw problem;

            if (account.Balance < dto.Amount)
                throw new InsufficientFundsException("Insufficient funds.");

            side.Debit(dto.Amount, now);

            var transaction = new Transaction
            {
                FromAccountId = account.Id,
                Amount = dto.Amount,
                Currency = account.Currency,
                Type = TransactionType.Withdrawal,
                Status = TransactionStatus.Completed,
                Description = dto.Description,
                InitiatedByUserId = _currentUser.UserId,
                IdempotencyKey = idempotencyKey,
                CreatedTime = now,
                UpdatedTime = now
            };

            await _transactionRepository.AddAsync(transaction, cancellationToken);
            await RecordCashMovementAsync(AuditAction.Withdrawal, account, dto.Amount, "from", cancellationToken);

            try
            {
                await _transactionRepository.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning(
                    "Concurrency conflict while withdrawing {Amount} {Currency} from account {AccountId} (admin {AdminId})",
                    dto.Amount, account.Currency, account.Id, _currentUser.UserId);

                throw new ConflictException("The balance changed while processing. Please retry.");
            }

            _logger.LogInformation(
                "Withdrawal {TransactionId} completed: {Amount} {Currency} from account {AccountId} by admin {AdminId}",
                transaction.Id, transaction.Amount, transaction.Currency, account.Id, _currentUser.UserId);

            return transaction;
        }

        private Task RecordCashMovementAsync(
            AuditAction action, Account account, decimal amount, string direction, CancellationToken cancellationToken) =>
            _audit.RecordAsync(action, account.AppUserId,
                string.Create(CultureInfo.InvariantCulture, $"{amount:N2} {account.Currency} {direction} account {account.AccountNumber}"),
                cancellationToken);

        // Admin only: 
        public async Task<PagedResult<TransactionAdminListDto>> GetAllAsync(
            int page = 1, int pageSize = 10, TransactionType? type = null, TransactionStatus? status = null,
            CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsAdmin)
            {
                _logger.LogWarning("Access denied: user {UserId} tried to list all transactions without the Admin role", _currentUser.UserId);
                throw new ForbiddenException("This action requires the Admin role.");
            }

            var query = _transactionRepository.GetByExpression(asNoTracking: true);
            if (type is not null)
                query = query.Where(t => t.Type == type.Value);
            if (status is not null)
                query = query.Where(t => t.Status == status.Value);

            var totalCount = await query.CountAsync(cancellationToken);
            pageSize = Paging.NormalizeSize(pageSize, defaultSize: 10);
            page = Paging.NormalizePage(page, pageSize, totalCount);

            var items = await query
                .OrderByDescending(t => t.CreatedTime)
                .ThenByDescending(t => t.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new TransactionAdminListDto(
                    t.Id,
                    t.Type,
                    t.Status,
                    t.Amount,
                    t.Currency,
                    t.Description,
                    t.CreatedTime,
                    t.FromAccount != null ? t.FromAccount.AccountNumber : null,
                    t.FromCard != null ? t.FromCard.CardNumberLast4 : null,
                    t.FromAccount != null ? t.FromAccount.User.FullName
                        : t.FromCard != null ? t.FromCard.Account.User.FullName : null,
                    t.ToAccount != null ? t.ToAccount.AccountNumber : null,
                    t.ToCard != null ? t.ToCard.CardNumberLast4 : null,
                    t.ToAccount != null ? t.ToAccount.User.FullName
                        : t.ToCard != null ? t.ToCard.Account.User.FullName : null))
                .ToListAsync(cancellationToken);

            return new PagedResult<TransactionAdminListDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<TransactionGetDto> GetByIdAsync(string appUserId, int transactionId, CancellationToken cancellationToken = default)
        {
            EnsureCaller(appUserId);

            var transaction = await _transactionRepository
                .GetByExpression(asNoTracking: true, expression: OwnedBy(appUserId))
                .Where(t => t.Id == transactionId)
                .Select(ToDto)
                .FirstOrDefaultAsync(cancellationToken);

            return transaction ?? throw new NotFoundException("Transaction was not found.");
        }

        public async Task<PagedResult<TransactionGetDto>> GetMyTransactionsAsync(
            string appUserId, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
        {
            EnsureCaller(appUserId);

            var query = _transactionRepository.GetByExpression(asNoTracking: true, expression: OwnedBy(appUserId));

            var totalCount = await query.CountAsync(cancellationToken);
            pageSize = Paging.NormalizeSize(pageSize, defaultSize: 10);
            page = Paging.NormalizePage(page, pageSize, totalCount);

            var items = await query
                .OrderByDescending(t => t.CreatedTime)
                .ThenByDescending(t => t.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(ToDto)
                .ToListAsync(cancellationToken);

            return new PagedResult<TransactionGetDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        // ─────────────────────── Moving money only once ───────────────────────

        // Runs the operation, unless this user already completed it with the same key: then the first result is returned
        // and no money moves. Without a key every call is a new operation.
        private async Task<Transaction> ExecuteOnceAsync(
            string userId, string? idempotencyKey, Func<Transaction, bool> isSameRequest,
            Func<Task<Transaction>> execute, CancellationToken cancellationToken)
        {
            if (idempotencyKey is null)
                return await execute();

            var previous = await FindByKeyAsync(userId, idempotencyKey, cancellationToken);
            if (previous is not null)
                return Replay(previous, userId, isSameRequest);

            try
            {
                return await execute();
            }
            catch (Exception ex) when (ex is AppException or DbUpdateException)
            {
                // The same request may have completed a moment ago in parallel. That makes this one fail on the row
                // version, on the unique key, or on a rule such as the balance that the first one already used up.
                previous = await FindByKeyAsync(userId, idempotencyKey, cancellationToken);
                if (previous is null)
                    throw;

                return Replay(previous, userId, isSameRequest);
            }
        }

        private Task<Transaction?> FindByKeyAsync(string userId, string idempotencyKey, CancellationToken cancellationToken) =>
            _transactionRepository
                .GetByExpression(asNoTracking: true,
                    expression: t => t.InitiatedByUserId == userId && t.IdempotencyKey == idempotencyKey)
                .FirstOrDefaultAsync(cancellationToken);

        private Transaction Replay(Transaction previous, string userId, Func<Transaction, bool> isSameRequest)
        {
            if (!isSameRequest(previous))
            {
                _logger.LogWarning(
                    "User {UserId} reused the idempotency key of transaction {TransactionId} for a different request",
                    userId, previous.Id);

                throw new IdempotencyKeyReusedException("This idempotency key was already used for a different transaction.");
            }

            _logger.LogInformation(
                "Repeated request by user {UserId}: returning transaction {TransactionId}, no money was moved",
                userId, previous.Id);

            return previous;
        }

        private static void EnsureValidKey(string? idempotencyKey)
        {
            if (idempotencyKey is not null && (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > MaxIdempotencyKeyLength))
                throw new BadRequestException($"The idempotency key must have between 1 and {MaxIdempotencyKeyLength} characters.");
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        private sealed class TransferSide
        {
            public Account? Account { get; init; }
            public Card? Card { get; init; }

            public string OwnerId => Account?.AppUserId ?? Card!.Account.AppUserId;
            public Currency Currency => Account?.Currency ?? Card!.Account.Currency;
            public decimal Balance => Account?.Balance ?? Card!.Balance;

            public void Debit(decimal amount, DateTime now)
            {
                if (Account is not null) { Account.Balance -= amount; Account.UpdatedTime = now; }
                else { Card!.Balance -= amount; Card.UpdatedTime = now; }
            }

            public void Credit(decimal amount, DateTime now)
            {
                if (Account is not null) { Account.Balance += amount; Account.UpdatedTime = now; }
                else { Card!.Balance += amount; Card.UpdatedTime = now; }
            }
        }

        private async Task<TransferSide> LoadSideAsync(int? accountId, int? cardId, string label, CancellationToken cancellationToken)
        {
            if (accountId.HasValue)
            {
                var account = await _accountRepository.GetByIdAsync(accountId.Value, cancellationToken)
                    ?? throw new NotFoundException($"{label} account or card was not found.");
                return new TransferSide { Account = account };
            }

            var card = await _cardRepository
                .GetByExpression(false, c => c.Id == cardId!.Value, c => c.Account)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException($"{label} account or card was not found.");

            return new TransferSide { Card = card };
        }

        private static Exception? FindProblem(TransferSide side, string label, DateTime now)
        {
            var account = side.Account ?? side.Card!.Account;

            switch (account.Status)
            {
                case AccountStatus.Frozen: return new AccountFrozenException($"{label} account is frozen.");
                case AccountStatus.Closed: return new AccountClosedException($"{label} account is closed.");
                case AccountStatus.Blocked: return new InvalidTransactionException($"{label} account is blocked.");
            }

            if (side.Card is { } card)
            {
                if (card.Status != CardStatus.Active)
                    return new InvalidTransactionException($"{label} card is {card.Status}.");
                if (card.ExpiryDate <= now)
                    return new InvalidTransactionException($"{label} card has expired.");
            }

            return null;
        }

        private async Task EnsureDailyLimitAsync(string appUserId, Card card, decimal amount, DateTime now, CancellationToken cancellationToken)
        {
            var startOfDay = now.Date;
            var spentToday = await _transactionRepository
                .GetByExpression(asNoTracking: true,
                    expression: t => t.FromCardId == card.Id
                                  && t.Status == TransactionStatus.Completed
                                  && t.CreatedTime >= startOfDay)
                .SumAsync(t => t.Amount, cancellationToken);

            if (spentToday + amount > card.DailyLimit)
            {
                _logger.LogWarning(
                    "Transfer rejected for user {UserId}: daily limit of card {CardId} would be exceeded by {Amount}",
                    appUserId, card.Id, amount);

                throw new DailyLimitExceededException("Daily card limit exceeded.");
            }
        }

        private void EnsureCaller(string appUserId)
        {
            if (appUserId == _currentUser.UserId)
                return;

            _logger.LogWarning(
                "Access denied: user {UserId} called a transaction operation on behalf of user {TargetUserId}",
                _currentUser.UserId, appUserId);

            throw new ForbiddenException("You can only perform this action for your own account.");
        }

        private static readonly Expression<Func<Transaction, TransactionGetDto>> ToDto = t => new TransactionGetDto(
            t.Id,
            t.FromAccountId,
            t.ToAccountId,
            t.FromCardId,
            t.ToCardId,
            t.Amount,
            t.Currency,
            t.Type,
            t.Status,
            t.Description,
            t.CreatedTime,
            t.FromAccount != null ? t.FromAccount.AccountNumber.Substring(t.FromAccount.AccountNumber.Length - 4) : null,
            t.FromCard != null ? t.FromCard.CardNumberLast4 : null,
            t.ToAccount != null ? t.ToAccount.AccountNumber.Substring(t.ToAccount.AccountNumber.Length - 4) : null,
            t.ToCard != null ? t.ToCard.CardNumberLast4 : null);

        private static Expression<Func<Transaction, bool>> OwnedBy(string userId) =>
            t => (t.FromAccount != null && t.FromAccount.AppUserId == userId)
              || (t.ToAccount != null && t.ToAccount.AppUserId == userId)
              || (t.FromCard != null && t.FromCard.Account.AppUserId == userId)
              || (t.ToCard != null && t.ToCard.Account.AppUserId == userId);
    }
}