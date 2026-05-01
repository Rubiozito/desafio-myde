using desafioMyde.Common.RateLimiting;
using desafioMyde.Modules.Auth.DTOs;
using desafioMyde.Modules.Auth.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace desafioMyde.Modules.Auth.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[Tags("Auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Authenticates a user and returns a JWT token.</summary>
    /// <remarks>Rate-limited to 10 attempts per minute per IP address.</remarks>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var response = await authService.LoginAsync(request);
        if (response is null)
            return Unauthorized(new { message = "Invalid credentials." });
        return Ok(response);
    }
}
