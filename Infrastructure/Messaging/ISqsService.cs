namespace desafioMyde.Infrastructure.Messaging;

public interface ISqsService
{
    Task EnqueueSimulationAsync(Guid proposalId);
    Task EnqueueSubmissionAsync(Guid proposalId);
}

