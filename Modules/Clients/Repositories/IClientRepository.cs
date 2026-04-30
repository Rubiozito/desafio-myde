using desafioMyde.Domain.Entities;

namespace desafioMyde.Modules.Clients.Repositories;

public interface IClientRepository
{
    Task<Client?> GetByIdAsync(Guid id, Guid tenantId);
    Task<(IEnumerable<Client> Items, int TotalCount)> GetPagedAsync(Guid tenantId, int page, int pageSize);
    Task<bool> ExistsByCpfAsync(string cpf, Guid tenantId);
    Task AddAsync(Client client);
    Task UpdateAsync(Client client);
    Task SaveChangesAsync();
}

