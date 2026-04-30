namespace desafioMyde.Domain.Entities;

public class Client
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Cpf { get; set; } = string.Empty; // 11 digits, unique per tenant
    public DateOnly BirthDate { get; set; }
    public string Phone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid CreatedBy { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public User Creator { get; set; } = null!;
    public ICollection<Proposal> Proposals { get; set; } = [];
}

