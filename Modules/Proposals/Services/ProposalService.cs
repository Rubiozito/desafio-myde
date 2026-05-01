using System.Text.Json;
using desafioMyde.Common.Exceptions;
using desafioMyde.Common.Pagination;
using desafioMyde.Domain.Entities;
using desafioMyde.Domain.Enums;
using desafioMyde.Infrastructure.Messaging;
using desafioMyde.Modules.Proposals.DTOs;
using desafioMyde.Modules.Proposals.Repositories;

namespace desafioMyde.Modules.Proposals.Services;

public class ProposalService(
    IProposalRepository repository,
    ISqsService sqsService) : IProposalService
{
    public async Task<ProposalResponse> SimulateAsync(
        SimulateProposalRequest request, Guid tenantId, Guid userId)
    {
        var proposal = new Proposal
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ClientId = request.ClientId,
            Type = ProposalType.Simulacao,
            Amount = request.Amount,
            Installments = request.Installments,
            Status = ProposalStatus.Pending,
            CreatedBy = userId
        };

        await repository.AddAsync(proposal);
        await repository.SaveChangesAsync();

        // Enqueue async job — worker will call mock bank
        await sqsService.EnqueueSimulationAsync(proposal.Id);

        return ToResponse(proposal);
    }

    public async Task<ProposalResponse?> SubmitAsync(Guid proposalId, Guid tenantId, Guid userId)
    {
        var proposal = await repository.GetByIdAsync(proposalId, tenantId);
        if (proposal is null) return null;

        if (proposal.Status != ProposalStatus.Simulated)
            throw new BusinessRuleException("Only simulated proposals can be submitted.");

        proposal.Type = ProposalType.Proposta;
        proposal.Status = ProposalStatus.Pending;
        proposal.UpdatedAt = DateTime.UtcNow;

        await repository.UpdateAsync(proposal);
        await repository.SaveChangesAsync();

        // Enqueue async job — worker will call mock bank
        await sqsService.EnqueueSubmissionAsync(proposal.Id);

        return ToResponse(proposal);
    }

    public async Task<PagedResult<ProposalResponse>> GetAllAsync(ProposalFilterRequest filter, Guid tenantId)
    {
        var (items, total) = await repository.GetPagedAsync(
            tenantId, filter.Status, filter.Type, filter.ClientId,
            filter.CreatedFrom, filter.CreatedTo, filter.Page, filter.PageSize);
        return new PagedResult<ProposalResponse>(items.Select(ToResponse), total, filter.Page, filter.PageSize);
    }

    public async Task<ProposalResponse?> GetByIdAsync(Guid id, Guid tenantId)
    {
        var proposal = await repository.GetByIdAsync(id, tenantId);
        return proposal is null ? null : ToResponse(proposal);
    }

    private static ProposalResponse ToResponse(Proposal p)
    {
        object? bankResponse = null;
        if (p.BankResponse is not null)
        {
            try { bankResponse = JsonSerializer.Deserialize<object>(p.BankResponse); }
            catch { bankResponse = p.BankResponse; }
        }

        return new ProposalResponse(
            p.Id, p.TenantId, p.ClientId,
            p.Client?.Name,
            p.ExternalProtocol,
            p.Type, p.Amount, p.Installments,
            p.InterestRate, p.InstallmentValue,
            p.Status, bankResponse,
            p.CreatedAt, p.UpdatedAt);
    }
}

