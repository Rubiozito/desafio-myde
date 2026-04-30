using desafioMyde.Domain.Enums;

namespace desafioMyde.Domain.Entities;

public class Proposal
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ClientId { get; set; }
    public string? ExternalProtocol { get; set; }
    public ProposalType Type { get; set; }
    public decimal Amount { get; set; }
    public int Installments { get; set; }
    public decimal? InterestRate { get; set; }      // returned by bank
    public decimal? InstallmentValue { get; set; }  // returned by bank
    public ProposalStatus Status { get; set; } = ProposalStatus.Pending;
    public string? BankResponse { get; set; }       // JSON stored as string (maps to JSONB)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Guid CreatedBy { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public Client Client { get; set; } = null!;
    public User Creator { get; set; } = null!;
}

