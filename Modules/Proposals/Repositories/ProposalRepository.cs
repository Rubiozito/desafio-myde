using desafioMyde.Domain.Entities;
using desafioMyde.Domain.Enums;
using desafioMyde.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace desafioMyde.Modules.Proposals.Repositories;

public class ProposalRepository(AppDbContext db) : IProposalRepository
{
    public async Task<Proposal?> GetByIdAsync(Guid id, Guid tenantId) =>
        await db.Proposals.FirstOrDefaultAsync(p => p.Id == id && (tenantId == Guid.Empty || p.TenantId == tenantId));

    public async Task<Proposal?> GetByIdWithClientAsync(Guid id) =>
        await db.Proposals
            .Include(p => p.Client)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Proposal?> GetByExternalProtocolAsync(string protocol) =>
        await db.Proposals.Include(p => p.Client).FirstOrDefaultAsync(p => p.ExternalProtocol == protocol);

    public async Task<(IEnumerable<Proposal> Items, int TotalCount)> GetPagedAsync(
        Guid tenantId, ProposalStatus? status, ProposalType? type, Guid? clientId, int page, int pageSize)
    {
        var query = db.Proposals.Where(p => p.TenantId == tenantId);
        if (status.HasValue) query = query.Where(p => p.Status == status.Value);
        if (type.HasValue) query = query.Where(p => p.Type == type.Value);
        if (clientId.HasValue) query = query.Where(p => p.ClientId == clientId.Value);
        query = query.OrderByDescending(p => p.CreatedAt);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task AddAsync(Proposal proposal) => await db.Proposals.AddAsync(proposal);

    public Task UpdateAsync(Proposal proposal)
    {
        db.Proposals.Update(proposal);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync() => await db.SaveChangesAsync();
}

