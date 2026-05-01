using desafioMyde.Common.RateLimiting;
using desafioMyde.Modules.Webhooks.DTOs;
using desafioMyde.Modules.Webhooks.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace desafioMyde.Modules.Webhooks.Controllers;

[ApiController]
[Route("api/webhooks")]
[EnableRateLimiting(RateLimitPolicies.Webhook)]
public class WebhooksController(IWebhookService webhookService) : ControllerBase
{
    /// <summary>
    /// Receives async callbacks from the Mock Bank.
    /// Intentionally unauthenticated (called by external bank service).
    /// </summary>
    [HttpPost("bank-callback")]
    public async Task<IActionResult> BankCallback([FromBody] BankCallbackRequest payload)
    {
        await webhookService.ProcessBankCallbackAsync(payload);
        return Ok();
    }
}

