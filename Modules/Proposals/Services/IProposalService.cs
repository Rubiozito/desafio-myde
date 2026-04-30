using desafioMyde.Common.Pagination;
using desafioMyde.Modules.Proposals.DTOs;

namespace desafioMyde.Modules.Proposals.Services;

public interface IProposalService
{
    Task<ProposalResponse> SimulateAsync(SimulateProposalRequest request, Guid tenantId, Guid userId);
    Task<ProposalResponse?> SubmitAsync(Guid proposalId, Guid tenantId, Guid userId);
    Task<PagedResult<ProposalResponse>> GetAllAsync(ProposalFilterRequest filter, Guid tenantId);
    Task<ProposalResponse?> GetByIdAsync(Guid id, Guid tenantId);
}

