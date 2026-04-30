using desafioMyde.Common.Pagination;
using desafioMyde.Modules.Clients.DTOs;

namespace desafioMyde.Modules.Clients.Services;

public interface IClientService
{
    Task<ClientResponse> CreateAsync(CreateClientRequest request, Guid tenantId, Guid userId);
    Task<PagedResult<ClientResponse>> GetAllAsync(Guid tenantId, int page, int pageSize);
    Task<ClientResponse?> GetByIdAsync(Guid id, Guid tenantId);
    Task<ClientResponse?> UpdateAsync(Guid id, UpdateClientRequest request, Guid tenantId);
}

