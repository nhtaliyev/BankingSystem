using BankingSystem.API.RateLimiting;
using BankingSystem.Core.Enums;
using BankingSystem.Business.PaginatedLists;
using BankingSystem.Business.DTOs.TransactionDTOs;
using BankingSystem.Business.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BankingSystem.API.Controllers
{
    [ApiController]
    [Route("api/transactions")]
    [Authorize]
    [Produces("application/json")]
    public class TransactionsController : ControllerBase
    {
        // Optional. Sending the same key again returns the first result instead of moving the money twice.
        private const string IdempotencyKeyHeader = "Idempotency-Key";

        private readonly ITransactionService _transactionService;
        private readonly ICurrentUserService _currentUser;

        public TransactionsController(
            ITransactionService transactionService,
            ICurrentUserService currentUser)
        {
            _transactionService = transactionService;
            _currentUser = currentUser;
        }

        private string CallerId => _currentUser.UserId;

        [HttpPost("transfer")]
        [EnableRateLimiting(RateLimitPolicies.Transfer)]
        [ProducesResponseType(typeof(TransactionGetDto), StatusCodes.Status201Created)]
        public async Task<ActionResult<TransactionGetDto>> Transfer(
            [FromBody] TransactionCreateDto dto,
            [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
            CancellationToken cancellationToken)
        {
            var transaction = await _transactionService.TransferAsync(CallerId, dto, idempotencyKey, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = transaction.Id }, transaction);
        }

        [HttpPost("deposit")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(TransactionGetDto), StatusCodes.Status201Created)]
        public async Task<ActionResult<TransactionGetDto>> Deposit(
            [FromBody] DepositDto dto,
            [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
            CancellationToken cancellationToken)
        {
            var transaction = await _transactionService.DepositAsync(dto, idempotencyKey, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, transaction);
        }

        [HttpPost("withdraw")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(TransactionGetDto), StatusCodes.Status201Created)]
        public async Task<ActionResult<TransactionGetDto>> Withdraw(
            [FromBody] WithdrawalDto dto,
            [FromHeader(Name = IdempotencyKeyHeader)] string? idempotencyKey,
            CancellationToken cancellationToken)
        {
            var transaction = await _transactionService.WithdrawAsync(dto, idempotencyKey, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, transaction);
        }

        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(PagedResult<TransactionAdminListDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<TransactionAdminListDto>>> GetAll(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] TransactionType? type = null,
            [FromQuery] TransactionStatus? status = null,
            CancellationToken cancellationToken = default)
        {
            return Ok(await _transactionService.GetAllAsync(page, pageSize, type, status, cancellationToken));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(TransactionGetDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<TransactionGetDto>> GetById(int id, CancellationToken cancellationToken)
        {
            var transaction = await _transactionService.GetByIdAsync(CallerId, id, cancellationToken);
            return Ok(transaction);
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<TransactionGetDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<TransactionGetDto>>> GetMine(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            var result = await _transactionService.GetMyTransactionsAsync(CallerId, page, pageSize, cancellationToken);
            return Ok(result);
        }
    }
}