using desafioMyde.Common.Extensions;
using desafioMyde.Common.Pagination;
using desafioMyde.Common.RateLimiting;
using desafioMyde.Modules.Proposals.DTOs;
using desafioMyde.Modules.Proposals.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace desafioMyde.Modules.Proposals.Controllers;

[ApiController]
[Route("api/proposals")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.Api)]
[Tags("Proposals")]
public class ProposalsController(IProposalService proposalService) : ControllerBase
{
    /// <summary>Request a credit simulation (async — returns 202 Accepted).</summary>
    /// <remarks>
    /// Creates a proposal with status **Pending** and enqueues it for processing via SQS.
    /// The worker calls the Mock Bank; the result arrives via `POST /api/webhooks/bank-callback`.
    /// </remarks>
    [HttpPost("simulate")]
    [ProducesResponseType(typeof(ProposalResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Simulate([FromBody] SimulateProposalRequest request)
    {
        var (tenantId, userId) = User.GetTenantAndUser();
        var result = await proposalService.SimulateAsync(request, tenantId, userId);
        return AcceptedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Submit an approved simulation as a full proposal (async — returns 202 Accepted).</summary>
    /// <remarks>
    /// The proposal must be in **Simulated** status. Enqueues an inclusion request to the Mock Bank.
    /// </remarks>
    [HttpPost("{id:guid}/submit")]
    [ProducesResponseType(typeof(ProposalResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Submit(Guid id)
    {
        var (tenantId, userId) = User.GetTenantAndUser();
        var result = await proposalService.SubmitAsync(id, tenantId, userId);
        return result is null ? NotFound() : Accepted(result);
    }

    /// <summary>List proposals with optional filters and pagination (tenant-scoped).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ProposalResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetAll([FromQuery] ProposalFilterRequest filter)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await proposalService.GetAllAsync(filter, tenantId);
        return Ok(result);
    }

    /// <summary>Get a specific proposal by ID (tenant-scoped).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProposalResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await proposalService.GetByIdAsync(id, tenantId);
        return result is null ? NotFound() : Ok(result);
    }
}
