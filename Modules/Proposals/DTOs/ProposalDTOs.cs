using desafioMyde.Domain.Enums;

namespace desafioMyde.Modules.Proposals.DTOs;

// ── Requests ──────────────────────────────────────────────────────────────────

public record SimulateProposalRequest(
    Guid ClientId,
    decimal Amount,
    int Installments
);

// ── Responses ─────────────────────────────────────────────────────────────────

public record ProposalResponse(
    Guid Id,
    Guid TenantId,
    Guid ClientId,
    string? ExternalProtocol,
    ProposalType Type,
    decimal Amount,
    int Installments,
    decimal? InterestRate,
    decimal? InstallmentValue,
    ProposalStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

// ── Filters ───────────────────────────────────────────────────────────────────

public record ProposalFilterRequest(
    ProposalStatus? Status = null,
    ProposalType? Type = null,
    Guid? ClientId = null,
    int Page = 1,
    int PageSize = 20
);

