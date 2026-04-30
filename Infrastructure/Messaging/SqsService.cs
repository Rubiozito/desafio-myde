using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Configuration;

namespace desafioMyde.Infrastructure.Messaging;

/// <summary>
/// Publishes messages to AWS SQS (LocalStack in development).
/// Each message carries the proposalId and a job type so the worker knows what to do.
/// </summary>
public class SqsService(IAmazonSQS sqsClient, IConfiguration config) : ISqsService
{
    private readonly string _queueUrl = config["Sqs:QueueUrl"]
        ?? throw new InvalidOperationException("Sqs:QueueUrl is not configured.");

    public Task EnqueueSimulationAsync(Guid proposalId) =>
        SendMessageAsync(new { ProposalId = proposalId, JobType = "simulate" });

    public Task EnqueueSubmissionAsync(Guid proposalId) =>
        SendMessageAsync(new { ProposalId = proposalId, JobType = "submit" });

    private async Task SendMessageAsync(object payload)
    {
        var request = new SendMessageRequest
        {
            QueueUrl = _queueUrl,
            MessageBody = JsonSerializer.Serialize(payload)
        };
        await sqsClient.SendMessageAsync(request);
    }
}

