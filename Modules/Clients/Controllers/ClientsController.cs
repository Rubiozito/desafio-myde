using desafioMyde.Common.Extensions;
using desafioMyde.Common.RateLimiting;
using desafioMyde.Modules.Clients.DTOs;
using desafioMyde.Modules.Clients.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace desafioMyde.Modules.Clients.Controllers;

[ApiController]
[Route("api/clients")]
[Authorize]
[EnableRateLimiting(RateLimitPolicies.Api)]
public class ClientsController(IClientService clientService) : ControllerBase
{
    /// <summary>Register a new client for the current tenant.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateClientRequest request)
    {
        var (tenantId, userId) = User.GetTenantAndUser();
        var result = await clientService.CreateAsync(request, tenantId, userId);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>List clients with pagination (tenant-scoped).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await clientService.GetAllAsync(tenantId, page, pageSize);
        return Ok(result);
    }

    /// <summary>Get a specific client by ID (tenant-scoped).</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await clientService.GetByIdAsync(id, tenantId);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Update a client (tenant-scoped).</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClientRequest request)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await clientService.UpdateAsync(id, request, tenantId);
        return result is null ? NotFound() : Ok(result);
    }
}

