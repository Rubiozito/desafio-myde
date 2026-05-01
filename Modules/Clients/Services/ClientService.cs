using desafioMyde.Common.Exceptions;
using desafioMyde.Common.Pagination;
using desafioMyde.Common.Validators;
using desafioMyde.Domain.Entities;
using desafioMyde.Modules.Clients.DTOs;
using desafioMyde.Modules.Clients.Repositories;

namespace desafioMyde.Modules.Clients.Services;

public class ClientService(IClientRepository repository) : IClientService
{
    public async Task<ClientResponse> CreateAsync(CreateClientRequest request, Guid tenantId, Guid userId)
    {
        if (!CpfValidator.IsValid(request.Cpf))
            throw new BusinessRuleException($"CPF '{request.Cpf}' is not valid.");

        // Normalise: store only the 11 digits, regardless of input formatting
        var normalizedCpf = new string(request.Cpf.Where(char.IsDigit).ToArray());

        if (await repository.ExistsByCpfAsync(normalizedCpf, tenantId))
            throw new DuplicatedItemException($"CPF '{request.Cpf}' already registered for this tenant.");

        var client = new Client
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Cpf = normalizedCpf,
            BirthDate = request.BirthDate,
            Phone = request.Phone,
            CreatedBy = userId
        };

        await repository.AddAsync(client);
        await repository.SaveChangesAsync();
        return ToResponse(client);
    }

    public async Task<PagedResult<ClientResponse>> GetAllAsync(Guid tenantId, int page, int pageSize)
    {
        var (items, total) = await repository.GetPagedAsync(tenantId, page, pageSize);
        return new PagedResult<ClientResponse>(items.Select(ToResponse), total, page, pageSize);
    }

    public async Task<ClientResponse?> GetByIdAsync(Guid id, Guid tenantId)
    {
        var client = await repository.GetByIdAsync(id, tenantId);
        return client is null ? null : ToResponse(client);
    }

    public async Task<ClientResponse?> UpdateAsync(Guid id, UpdateClientRequest request, Guid tenantId)
    {
        var client = await repository.GetByIdAsync(id, tenantId);
        if (client is null) return null;

        if (request.Name is not null) client.Name = request.Name;
        if (request.BirthDate.HasValue) client.BirthDate = request.BirthDate.Value;
        if (request.Phone is not null) client.Phone = request.Phone;

        await repository.UpdateAsync(client);
        await repository.SaveChangesAsync();
        return ToResponse(client);
    }

    private static ClientResponse ToResponse(Client c) =>
        new(c.Id, c.TenantId, c.Name, c.Cpf, c.BirthDate, c.Phone, c.CreatedAt);
}

