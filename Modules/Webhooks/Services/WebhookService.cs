using System.Text.Json;
using desafioMyde.Domain.Enums;
using desafioMyde.Modules.Proposals.Repositories;
using desafioMyde.Modules.Webhooks.DTOs;

namespace desafioMyde.Modules.Webhooks.Services;

/// <summary>
/// Processes callbacks from the Mock Bank, updating proposal status and data.
/// </summary>
/// <remarks>
/// Idempotency guarantees:
/// <list type="bullet">
///   <item>Unknown protocol → silently ignored (bank may call with stale data).</item>
///   <item>Unknown event type → silently ignored.</item>
///   <item>Proposal already in the target status → no-op (exact duplicate delivery).</item>
///   <item>Proposal in a terminal state (Approved / Rejected / Cancelled) → no-op
///         (status must never be overwritten after a final decision).</item>
/// </list>
/// </remarks>
public class WebhookService(IProposalRepository proposalRepository) : IWebhookService
{
    private static readonly Dictionary<string, ProposalStatus> EventStatusMap = new()
    {
        ["simulation_completed"] = ProposalStatus.Simulated,
        ["simulation_failed"]    = ProposalStatus.SimulationFailed,
        ["proposal_approved"]    = ProposalStatus.Approved,
        ["proposal_rejected"]    = ProposalStatus.Rejected,
    };

    /// <summary>
    /// Immutable terminal states — once reached, no callback may change the proposal status.
    /// </summary>
    private static readonly HashSet<ProposalStatus> TerminalStatuses =
    [
        ProposalStatus.Approved,
        ProposalStatus.Rejected,
        ProposalStatus.Cancelled,
    ];

    public async Task ProcessBankCallbackAsync(BankCallbackRequest payload)
    {
        var proposal = await proposalRepository.GetByExternalProtocolAsync(payload.Protocol);
        if (proposal is null) return; // Unknown protocol — ignore

        if (!EventStatusMap.TryGetValue(payload.Event, out var newStatus)) return; // Unknown event — ignore

        // ── Idempotency guard 1: already in the target status (duplicate delivery) ──
        if (proposal.Status == newStatus) return;

        // ── Idempotency guard 2: terminal state — never overwrite a final decision ──
        if (TerminalStatuses.Contains(proposal.Status)) return;

        proposal.Status      = newStatus;
        proposal.BankResponse = JsonSerializer.Serialize(payload);
        proposal.UpdatedAt   = DateTime.UtcNow;

        if (payload.Data is not null)
        {
            proposal.InterestRate     = payload.Data.InterestRate;
            proposal.InstallmentValue = payload.Data.InstallmentValue;
        }

        await proposalRepository.UpdateAsync(proposal);
        await proposalRepository.SaveChangesAsync();
    }
}

