namespace desafioMyde.Modules.Clients.DTOs;

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreateClientRequest(
    string Name,
    string Cpf,
    DateOnly BirthDate,
    string Phone
);

public record UpdateClientRequest(
    string? Name,
    DateOnly? BirthDate,
    string? Phone
);

// ── Responses ─────────────────────────────────────────────────────────────────

public record ClientResponse(
    Guid Id,
    Guid TenantId,
    string Name,
    string Cpf,
    DateOnly BirthDate,
    string Phone,
    DateTime CreatedAt
);

