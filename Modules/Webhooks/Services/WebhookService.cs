using System.Text.Json;
using desafioMyde.Domain.Enums;
using desafioMyde.Modules.Proposals.Repositories;
using desafioMyde.Modules.Webhooks.DTOs;

namespace desafioMyde.Modules.Webhooks.Services;

/// <summary>
/// Processes callbacks from the Mock Bank, updating proposal status and data.
/// Idempotent: re-processing the same protocol won't cause side effects if status hasn't changed.
/// </summary>
public class WebhookService(IProposalRepository proposalRepository) : IWebhookService
{
    private static readonly Dictionary<string, ProposalStatus> EventStatusMap = new()
    {
        ["simulation_completed"] = ProposalStatus.Simulated,
        ["simulation_failed"]    = ProposalStatus.SimulationFailed,
        ["proposal_approved"]    = ProposalStatus.Approved,
        ["proposal_rejected"]    = ProposalStatus.Rejected,
    };

    public async Task ProcessBankCallbackAsync(BankCallbackRequest payload)
    {
        var proposal = await proposalRepository.GetByExternalProtocolAsync(payload.Protocol);
        if (proposal is null) return; // Unknown protocol — ignore

        if (!EventStatusMap.TryGetValue(payload.Event, out var newStatus)) return;

        proposal.Status = newStatus;
        proposal.BankResponse = JsonSerializer.Serialize(payload);
        proposal.UpdatedAt = DateTime.UtcNow;

        if (payload.Data is not null)
        {
            proposal.InterestRate = payload.Data.InterestRate;
            proposal.InstallmentValue = payload.Data.InstallmentValue;
        }

        await proposalRepository.UpdateAsync(proposal);
        await proposalRepository.SaveChangesAsync();
    }
}

