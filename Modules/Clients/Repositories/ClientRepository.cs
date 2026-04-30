using desafioMyde.Domain.Entities;
using desafioMyde.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace desafioMyde.Modules.Clients.Repositories;

public class ClientRepository(AppDbContext db) : IClientRepository
{
    public async Task<Client?> GetByIdAsync(Guid id, Guid tenantId) =>
        await db.Clients.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId);

    public async Task<(IEnumerable<Client> Items, int TotalCount)> GetPagedAsync(
        Guid tenantId, int page, int pageSize)
    {
        var query = db.Clients.Where(c => c.TenantId == tenantId).OrderByDescending(c => c.CreatedAt);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<bool> ExistsByCpfAsync(string cpf, Guid tenantId) =>
        await db.Clients.AnyAsync(c => c.Cpf == cpf && c.TenantId == tenantId);

    public async Task AddAsync(Client client) => await db.Clients.AddAsync(client);

    public Task UpdateAsync(Client client)
    {
        db.Clients.Update(client);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync() => await db.SaveChangesAsync();
}

