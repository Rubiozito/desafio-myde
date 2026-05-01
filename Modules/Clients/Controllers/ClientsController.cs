using desafioMyde.Common.Extensions;
using desafioMyde.Common.Pagination;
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
[Tags("Clients")]
public class ClientsController(IClientService clientService) : ControllerBase
{
    /// <summary>Register a new client for the current tenant.</summary>
    /// <remarks>CPF is validated using the official Brazilian check-digit algorithm and stored as 11 digits.</remarks>
    [HttpPost]
    [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Create([FromBody] CreateClientRequest request)
    {
        var (tenantId, userId) = User.GetTenantAndUser();
        var result = await clientService.CreateAsync(request, tenantId, userId);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>List clients with pagination (tenant-scoped).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ClientResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await clientService.GetAllAsync(tenantId, page, pageSize);
        return Ok(result);
    }

    /// <summary>Get a specific client by ID (tenant-scoped).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await clientService.GetByIdAsync(id, tenantId);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Update a client (tenant-scoped). CPF cannot be changed after registration.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ClientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClientRequest request)
    {
        var (tenantId, _) = User.GetTenantAndUser();
        var result = await clientService.UpdateAsync(id, request, tenantId);
        return result is null ? NotFound() : Ok(result);
    }
}
