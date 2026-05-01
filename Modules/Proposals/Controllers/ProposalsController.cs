using desafioMyde.Common.Extensions;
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
public class ProposalsController(IProposalService proposalService) : ControllerBase
{
    /// <summary>Request a credit simulation (async — returns 202).</summary>
    [HttpPost("simulate")]
    public async Task<IActionResult> Simulate([FromBody] SimulateProposalRequest request)
    {
        var (tenantId, userId) = User.GetTenantAndUser();
        var result = await proposalService.SimulateAsync(request, tenantId, userId);
        return AcceptedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Submit an approved simulation as a full proposal (async — returns 202).</summary>
    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id)
    {
        var (tenantId, userId) = User.GetTenantAndUser();
        var result = await proposalService.SubmitAsync(id, tenantId, userId);
        return result is null ? NotFound() : Accepted(result);
    }

    /// <summary>List proposals with optional filters and pagination.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ProposalFilterRequest filter)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await proposalService.GetAllAsync(filter, tenantId);
        return Ok(result);
    }

    /// <summary>Get a specific proposal by ID.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await proposalService.GetByIdAsync(id, tenantId);
        return result is null ? NotFound() : Ok(result);
    }
}

