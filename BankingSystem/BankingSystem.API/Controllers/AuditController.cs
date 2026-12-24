using BankingSystem.Business.BankPolicies;
using BankingSystem.Business.DTOs.AuditDTOs;
using BankingSystem.Business.Interfaces;
using BankingSystem.Business.PaginatedLists;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankingSystem.API.Controllers
{
    [ApiController]
    [Route("api/audit")]
    [Authorize(Roles = RoleNames.Admin)]
    [Produces("application/json")]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService)
        {
            _auditService = auditService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<AuditEntryDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<AuditEntryDto>>> GetAll(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? userId = null,
            CancellationToken cancellationToken = default)
        {
            return Ok(await _auditService.GetAllAsync(page, pageSize, userId, cancellationToken));
        }
    }
}
