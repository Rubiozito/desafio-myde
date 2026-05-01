using desafioMyde.Domain.Entities;
using desafioMyde.Domain.Enums;

namespace desafioMyde.Modules.Proposals.Repositories;

public interface IProposalRepository
{
    Task<Proposal?> GetByIdAsync(Guid id, Guid tenantId);
    Task<Proposal?> GetByIdWithClientAsync(Guid id);
    Task<Proposal?> GetByExternalProtocolAsync(string protocol);
    Task<(IEnumerable<Proposal> Items, int TotalCount)> GetPagedAsync(
        Guid tenantId, ProposalStatus? status, ProposalType? type, Guid? clientId,
        DateTime? createdFrom, DateTime? createdTo, int page, int pageSize);
    Task AddAsync(Proposal proposal);
    Task UpdateAsync(Proposal proposal);
    Task SaveChangesAsync();
}

