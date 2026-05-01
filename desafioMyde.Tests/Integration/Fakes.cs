using desafioMyde.Domain.Entities;
using desafioMyde.Infrastructure.ExternalServices;
using desafioMyde.Infrastructure.Messaging;

namespace desafioMyde.Tests.Integration;

/// <summary>No-op SQS service that records enqueued proposal IDs for test assertions.</summary>
public class FakeSqsService : ISqsService
{
    public List<Guid> EnqueuedSimulations { get; } = [];
    public List<Guid> EnqueuedSubmissions { get; } = [];

    public Task EnqueueSimulationAsync(Guid proposalId)
    {
        EnqueuedSimulations.Add(proposalId);
        return Task.CompletedTask;
    }

    public Task EnqueueSubmissionAsync(Guid proposalId)
    {
        EnqueuedSubmissions.Add(proposalId);
        return Task.CompletedTask;
    }
}

/// <summary>No-op Mock Bank client — integration tests don't call the external bank.</summary>
public class FakeMockBankClient : IMockBankClient
{
    public Task SimulateAsync(Proposal proposal) => Task.CompletedTask;
    public Task SubmitAsync(Proposal proposal) => Task.CompletedTask;
    public Task<object?> ConsultAsync(string protocol) => Task.FromResult<object?>(null);
    public Task CancelAsync(string protocol) => Task.CompletedTask;
}

