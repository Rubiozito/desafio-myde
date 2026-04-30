namespace desafioMyde.Modules.Auth.DTOs;

public record LoginRequest(string Email, string Password);

public record LoginResponse(string AccessToken, string TokenType = "Bearer");

