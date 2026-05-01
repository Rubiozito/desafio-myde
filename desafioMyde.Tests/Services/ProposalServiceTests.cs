using desafioMyde.Common.Exceptions;
using desafioMyde.Domain.Entities;
using desafioMyde.Domain.Enums;
using desafioMyde.Infrastructure.Messaging;
using desafioMyde.Modules.Proposals.DTOs;
using desafioMyde.Modules.Proposals.Repositories;
using desafioMyde.Modules.Proposals.Services;
using FluentAssertions;
using Moq;

namespace desafioMyde.Tests.Services;

public class ProposalServiceTests
{
    private readonly Mock<IProposalRepository> _repo = new();
    private readonly Mock<ISqsService> _sqs = new();
    private readonly ProposalService _sut;
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _clientId = Guid.NewGuid();

    public ProposalServiceTests()
    {
        _sut = new ProposalService(_repo.Object, _sqs.Object);
    }

    [Fact]
    public async Task SimulateAsync_ShouldCreatePendingProposalAndEnqueueSimulation()
    {
        _repo.Setup(r => r.AddAsync(It.IsAny<Proposal>())).Returns(Task.CompletedTask);
        _repo.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);
        _sqs.Setup(s => s.EnqueueSimulationAsync(It.IsAny<Guid>())).Returns(Task.CompletedTask);

        var result = await _sut.SimulateAsync(new SimulateProposalRequest(_clientId, 5000m, 12), _tenantId, _userId);

        result.Status.Should().Be(ProposalStatus.Pending);
        result.Type.Should().Be(ProposalType.Simulacao);
        result.TenantId.Should().Be(_tenantId);
        _sqs.Verify(s => s.EnqueueSimulationAsync(result.Id), Times.Once);
        _repo.Verify(r => r.AddAsync(It.IsAny<Proposal>()), Times.Once);
    }

    [Fact]
    public async Task SubmitAsync_WhenStatusIsNotSimulated_ShouldThrowInvalidOperationException()
    {
        var proposal = new Proposal { Id = Guid.NewGuid(), TenantId = _tenantId, Status = ProposalStatus.Processing };
        _repo.Setup(r => r.GetByIdAsync(proposal.Id, _tenantId)).ReturnsAsync(proposal);

        var act = async () => await _sut.SubmitAsync(proposal.Id, _tenantId, _userId);

        await act.Should().ThrowAsync<BusinessRuleException>().WithMessage("*simulated*");
        _sqs.Verify(s => s.EnqueueSubmissionAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task SubmitAsync_WhenProposalIsSimulated_ShouldChangeToPendingPropostaAndEnqueue()
    {
        var proposal = new Proposal
        {
            Id = Guid.NewGuid(), TenantId = _tenantId, ClientId = _clientId,
            Status = ProposalStatus.Simulated, Type = ProposalType.Simulacao,
            Amount = 5000m, Installments = 12, CreatedBy = _userId
        };
        _repo.Setup(r => r.GetByIdAsync(proposal.Id, _tenantId)).ReturnsAsync(proposal);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Proposal>())).Returns(Task.CompletedTask);
        _repo.Setup(r => r.SaveChangesAsync()).Returns(Task.CompletedTask);
        _sqs.Setup(s => s.EnqueueSubmissionAsync(It.IsAny<Guid>())).Returns(Task.CompletedTask);

        var result = await _sut.SubmitAsync(proposal.Id, _tenantId, _userId);

        result.Should().NotBeNull();
        result!.Status.Should().Be(ProposalStatus.Pending);
        result.Type.Should().Be(ProposalType.Proposta);
        _sqs.Verify(s => s.EnqueueSubmissionAsync(proposal.Id), Times.Once);
    }

    [Fact]
    public async Task SubmitAsync_WhenProposalNotFound_ShouldReturnNull()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _tenantId)).ReturnsAsync((Proposal?)null);

        var result = await _sut.SubmitAsync(Guid.NewGuid(), _tenantId, _userId);

        result.Should().BeNull();
        _sqs.Verify(s => s.EnqueueSubmissionAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProposalBelongsToAnotherTenant_ShouldReturnNull()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), _tenantId)).ReturnsAsync((Proposal?)null);

        var result = await _sut.GetByIdAsync(Guid.NewGuid(), _tenantId);

        result.Should().BeNull();
    }
}

