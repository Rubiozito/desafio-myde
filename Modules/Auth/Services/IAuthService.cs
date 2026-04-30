using desafioMyde.Modules.Auth.DTOs;

namespace desafioMyde.Modules.Auth.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
}

