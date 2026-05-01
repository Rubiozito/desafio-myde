using desafioMyde.Common.RateLimiting;
using desafioMyde.Modules.Webhooks.DTOs;
using desafioMyde.Modules.Webhooks.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace desafioMyde.Modules.Webhooks.Controllers;

[ApiController]
[Route("api/webhooks")]
[EnableRateLimiting(RateLimitPolicies.Webhook)]
[Tags("Webhooks")]
public class WebhooksController(IWebhookService webhookService) : ControllerBase
{
    /// <summary>Receives async callbacks from the Mock Bank.</summary>
    /// <remarks>
    /// Intentionally **unauthenticated** — called by the external bank service, not by API clients.
    ///
    /// Idempotency guarantees:
    /// - Unknown protocol → silently ignored (returns 200).
    /// - Duplicate delivery of the same event → no-op (returns 200).
    /// - Proposal already in a terminal state (Approved / Rejected / Cancelled) → no-op (returns 200).
    /// </remarks>
    [HttpPost("bank-callback")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> BankCallback([FromBody] BankCallbackRequest payload)
    {
        await webhookService.ProcessBankCallbackAsync(payload);
        return Ok();
    }
}
