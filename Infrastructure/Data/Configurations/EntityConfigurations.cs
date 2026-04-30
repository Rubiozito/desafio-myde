using desafioMyde.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace desafioMyde.Infrastructure.Data.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).IsRequired().HasMaxLength(200);
        builder.Property(t => t.Document).IsRequired().HasMaxLength(14);
        builder.HasIndex(t => t.Document).IsUnique();
    }
}

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(200);
        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>();
        builder.HasIndex(u => new { u.Email, u.TenantId }).IsUnique();
        builder.HasOne(u => u.Tenant).WithMany(t => t.Users).HasForeignKey(u => u.TenantId);
    }
}

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Cpf).IsRequired().HasMaxLength(11);
        builder.HasIndex(c => new { c.Cpf, c.TenantId }).IsUnique();
        builder.HasOne(c => c.Tenant).WithMany(t => t.Clients).HasForeignKey(c => c.TenantId);
        builder.HasOne(c => c.Creator).WithMany(u => u.CreatedClients)
               .HasForeignKey(c => c.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.Property(p => p.InterestRate).HasPrecision(10, 4);
        builder.Property(p => p.InstallmentValue).HasPrecision(18, 2);
        builder.Property(p => p.Status).HasConversion<string>();
        builder.Property(p => p.Type).HasConversion<string>();
        builder.Property(p => p.BankResponse).HasColumnType("jsonb");
        builder.HasIndex(p => p.ExternalProtocol);
        builder.HasIndex(p => new { p.TenantId, p.Status });
        builder.HasOne(p => p.Tenant).WithMany(t => t.Proposals).HasForeignKey(p => p.TenantId);
        builder.HasOne(p => p.Client).WithMany(c => c.Proposals).HasForeignKey(p => p.ClientId);
        builder.HasOne(p => p.Creator).WithMany(u => u.CreatedProposals)
               .HasForeignKey(p => p.CreatedBy).OnDelete(DeleteBehavior.Restrict);
    }
}

