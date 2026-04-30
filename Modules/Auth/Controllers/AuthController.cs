using desafioMyde.Modules.Auth.DTOs;
using desafioMyde.Modules.Auth.Services;
using Microsoft.AspNetCore.Mvc;

namespace desafioMyde.Modules.Auth.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Authenticates a user and returns a JWT token.</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        // TODO: call authService.LoginAsync, return 200 or 401
        var response = await authService.LoginAsync(request);
        if (response is null)
            return Unauthorized(new { message = "Invalid credentials." });
        return Ok(response);
    }
}

