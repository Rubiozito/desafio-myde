using desafioMyde.Domain.Entities;
using desafioMyde.Domain.Enums;
using desafioMyde.Modules.Proposals.Repositories;
using desafioMyde.Modules.Webhooks.DTOs;
using desafioMyde.Modules.Webhooks.Services;
using FluentAssertions;
using Moq;

namespace desafioMyde.Tests.Services;

public class WebhookServiceTests
{
    private readonly Mock<IProposalRepository> _repo = new();
    private readonly WebhookService _sut;

    public WebhookServiceTests()
    {
        _sut = new WebhookService(_repo.Object);
    }

    [Fact]
    public async Task ProcessBankCallbackAsync_WhenProtocolNotFound_ShouldNotThrowAndNotSave()
    {
        _repo.Setup(r => r.GetByExternalProtocolAsync(It.IsAny<string>())).ReturnsAsync((Proposal?)null);

        var act = async () => await _sut.ProcessBankCallbackAsync(
            new BankCallbackRequest("UNKNOWN-999", "simulation_completed", "approved", null));

        await act.Should().NotThrowAsync();
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ProcessBankCallbackAsync_WhenEventIsUnknown_ShouldNotChangeStatusOrSave()
    {
        var proposal = new Proposal { Id = Guid.NewGuid(), Status = ProposalStatus.Processing, ExternalProtocol = "MOCK-001" };
        _repo.Setup(r => r.GetByExternalProtocolAsync("MOCK-001")).ReturnsAsync(proposal);

        await _sut.ProcessBankCallbackAsync(new BankCallbackRequest("MOCK-001", "unknown_event", "approved", null));

        proposal.Status.Should().Be(ProposalStatus.Processing);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task ProcessBankCallbackAsync_WhenSimulationCompleted_ShouldSetSimulatedAndPersistRates()
    {
        var proposal = new Proposal { Id = Guid.NewGuid(), Status = ProposalStatus.Processing, ExternalProtocol = "MOCK-002" };
        _repo.Setup(r => r.GetByExternalProtocolAsync("MOCK-002")).ReturnsAsync(proposal);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Proposal>())).Returns(Task.CompletedTask);
        _repo.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        var data = new BankCallbackData(1.99m, 245.50m, 5891.99m, 5000m);
        await _sut.ProcessBankCallbackAsync(new BankCallbackRequest("MOCK-002", "simulation_completed", "approved", data));

        proposal.Status.Should().Be(ProposalStatus.Simulated);
        proposal.InterestRate.Should().Be(1.99m);
        proposal.InstallmentValue.Should().Be(245.50m);
        proposal.BankResponse.Should().NotBeNullOrEmpty();
        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ProcessBankCallbackAsync_WhenProposalApproved_ShouldSetApprovedStatus()
    {
        var proposal = new Proposal { Id = Guid.NewGuid(), Status = ProposalStatus.Submitted, ExternalProtocol = "MOCK-003" };
        _repo.Setup(r => r.GetByExternalProtocolAsync("MOCK-003")).ReturnsAsync(proposal);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Proposal>())).Returns(Task.CompletedTask);
        _repo.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        await _sut.ProcessBankCallbackAsync(new BankCallbackRequest("MOCK-003", "proposal_approved", "approved", null));

        proposal.Status.Should().Be(ProposalStatus.Approved);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ProcessBankCallbackAsync_WhenSimulationFailed_ShouldSetSimulationFailedStatus()
    {
        var proposal = new Proposal { Id = Guid.NewGuid(), Status = ProposalStatus.Processing, ExternalProtocol = "MOCK-004" };
        _repo.Setup(r => r.GetByExternalProtocolAsync("MOCK-004")).ReturnsAsync(proposal);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Proposal>())).Returns(Task.CompletedTask);
        _repo.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);

        await _sut.ProcessBankCallbackAsync(new BankCallbackRequest("MOCK-004", "simulation_failed", "rejected", null));

        proposal.Status.Should().Be(ProposalStatus.SimulationFailed);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }


    [Fact]
    public async Task ProcessBankCallbackAsync_WhenAlreadyInTargetStatus_ShouldBeNoOp()
    {
        // Proposal is already Simulated — same callback delivered twice, must be a no-op
        var proposal = new Proposal { Id = Guid.NewGuid(), Status = ProposalStatus.Simulated, ExternalProtocol = "MOCK-DUP-001" };
        _repo.Setup(r => r.GetByExternalProtocolAsync("MOCK-DUP-001")).ReturnsAsync(proposal);

        await _sut.ProcessBankCallbackAsync(new BankCallbackRequest("MOCK-DUP-001", "simulation_completed", "approved", null));

        proposal.Status.Should().Be(ProposalStatus.Simulated); // unchanged
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Proposal>()), Times.Never);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }


    [Theory]
    [InlineData(ProposalStatus.Approved)]
    [InlineData(ProposalStatus.Rejected)]
    [InlineData(ProposalStatus.Cancelled)]
    public async Task ProcessBankCallbackAsync_WhenProposalIsInTerminalState_ShouldBeNoOp(ProposalStatus terminalStatus)
    {
        var proposal = new Proposal { Id = Guid.NewGuid(), Status = terminalStatus, ExternalProtocol = "MOCK-TERM-001" };
        _repo.Setup(r => r.GetByExternalProtocolAsync("MOCK-TERM-001")).ReturnsAsync(proposal);

        // Attempt to overwrite a terminal status with any event
        await _sut.ProcessBankCallbackAsync(
            new BankCallbackRequest("MOCK-TERM-001", "simulation_completed", "approved", null));

        proposal.Status.Should().Be(terminalStatus); // unchanged
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Proposal>()), Times.Never);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}

