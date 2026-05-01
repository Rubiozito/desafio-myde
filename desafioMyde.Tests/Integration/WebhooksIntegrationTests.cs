using System.Net;
using System.Net.Http.Json;
using desafioMyde.Domain.Enums;
using desafioMyde.Infrastructure.Data;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace desafioMyde.Tests.Integration;

public class WebhooksIntegrationTests(CustomWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private static readonly object SimulationCompletedPayload = new
    {
        protocol = "MOCK-TEST-001",
        @event = "simulation_completed",
        status = "approved",
        data = new { interestRate = 1.99m, installmentValue = 245.50m, totalAmount = 5891.99m, approvedAmount = 5000m }
    };

    // ── POST /api/webhooks/bank-callback ──────────────────────────────────────

    [Fact]
    public async Task BankCallback_DoesNotRequireAuthentication()
    {
        // Public endpoint — no JWT required
        var response = await Client.PostAsJsonAsync("/api/webhooks/bank-callback",
            new { protocol = "UNKNOWN-XYZ", @event = "simulation_completed", status = "approved", data = (object?)null });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task BankCallback_WithUnknownProtocol_Returns200Idempotent()
    {
        var response = await Client.PostAsJsonAsync("/api/webhooks/bank-callback",
            new { protocol = "NONEXISTENT-PROTO", @event = "simulation_completed", status = "approved", data = (object?)null });

        // Should silently ignore unknown protocol (idempotent)
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task BankCallback_SimulationCompleted_UpdatesProposalToSimulated()
    {
        // Arrange: create a proposal directly in the DB (bypassing the worker)
        var token = await LoginAsync();
        var http  = AuthorizedClient(token);

        var clientResp = await http.PostAsJsonAsync("/api/clients",
            new { name = "Webhook Client", cpf = UniqueCpf(), birthDate = "1990-01-01", phone = "11900000000" });
        var clientId = (await ReadJsonAsync(clientResp)).GetProperty("id").GetString()!;

        var simResp = await http.PostAsJsonAsync("/api/proposals/simulate",
            new { clientId, amount = 5000, installments = 12 });
        var proposalId = Guid.Parse((await ReadJsonAsync(simResp)).GetProperty("id").GetString()!);

        // Manually set ExternalProtocol in DB (worker would do this in production)
        const string protocol = "MOCK-WEBHOOK-INTTEST-001";
        await WithDbAsync(async db =>
        {
            var proposal = await db.Proposals.FindAsync(proposalId);
            proposal!.ExternalProtocol = protocol;
            await db.SaveChangesAsync();
        });

        // Act: bank sends callback
        var response = await Client.PostAsJsonAsync("/api/webhooks/bank-callback", new
        {
            protocol,
            @event = "simulation_completed",
            status = "approved",
            data = new { interestRate = 2.5m, installmentValue = 430.10m, totalAmount = 5161.20m, approvedAmount = 5000m }
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        await WithDbAsync(async db =>
        {
            var updated = await db.Proposals.FindAsync(proposalId);
            updated!.Status.Should().Be(ProposalStatus.Simulated);
            updated.InterestRate.Should().Be(2.5m);
            updated.InstallmentValue.Should().Be(430.10m);
            updated.BankResponse.Should().NotBeNullOrEmpty();
        });
    }

    [Fact]
    public async Task BankCallback_ProposalApproved_UpdatesProposalToApproved()
    {
        var token = await LoginAsync();
        var http  = AuthorizedClient(token);

        var clientResp = await http.PostAsJsonAsync("/api/clients",
            new { name = "Approved Client", cpf = UniqueCpf(), birthDate = "1990-01-01", phone = "11900000000" });
        var clientId = (await ReadJsonAsync(clientResp)).GetProperty("id").GetString()!;

        var simResp = await http.PostAsJsonAsync("/api/proposals/simulate",
            new { clientId, amount = 8000, installments = 24 });
        var proposalId = Guid.Parse((await ReadJsonAsync(simResp)).GetProperty("id").GetString()!);

        const string protocol = "MOCK-WEBHOOK-INTTEST-002";
        await WithDbAsync(async db =>
        {
            var proposal = await db.Proposals.FindAsync(proposalId);
            proposal!.ExternalProtocol = protocol;
            proposal.Status = ProposalStatus.Processing; // simulate worker ran
            await db.SaveChangesAsync();
        });

        var response = await Client.PostAsJsonAsync("/api/webhooks/bank-callback", new
        {
            protocol,
            @event = "proposal_approved",
            status = "approved",
            data = (object?)null
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        await WithDbAsync(async db =>
        {
            var updated = await db.Proposals.FindAsync(proposalId);
            updated!.Status.Should().Be(ProposalStatus.Approved);
        });
    }

    [Fact]
    public async Task BankCallback_SimulationFailed_UpdatesProposalToSimulationFailed()
    {
        var token = await LoginAsync();
        var http  = AuthorizedClient(token);

        var clientResp = await http.PostAsJsonAsync("/api/clients",
            new { name = "Failed Client", cpf = UniqueCpf(), birthDate = "1990-01-01", phone = "11900000000" });
        var clientId = (await ReadJsonAsync(clientResp)).GetProperty("id").GetString()!;

        var simResp = await http.PostAsJsonAsync("/api/proposals/simulate",
            new { clientId, amount = 1000, installments = 3 });
        var proposalId = Guid.Parse((await ReadJsonAsync(simResp)).GetProperty("id").GetString()!);

        const string protocol = "MOCK-WEBHOOK-INTTEST-003";
        await WithDbAsync(async db =>
        {
            var proposal = await db.Proposals.FindAsync(proposalId);
            proposal!.ExternalProtocol = protocol;
            await db.SaveChangesAsync();
        });

        var response = await Client.PostAsJsonAsync("/api/webhooks/bank-callback", new
        {
            protocol,
            @event = "simulation_failed",
            status = "rejected",
            data = (object?)null
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        await WithDbAsync(async db =>
        {
            var updated = await db.Proposals.FindAsync(proposalId);
            updated!.Status.Should().Be(ProposalStatus.SimulationFailed);
        });
    }
}

