using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;
using desafioMyde.Domain.Enums;
using desafioMyde.Infrastructure.ExternalServices;
using desafioMyde.Modules.Proposals.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace desafioMyde.Infrastructure.Messaging;

/// <summary>
/// Background worker that polls SQS and calls the Mock Bank for each proposal job.
/// On failure the message becomes visible again after the visibility timeout → automatic retry.
/// </summary>
public class ProposalWorker(
    IAmazonSQS sqsClient,
    IConfiguration config,
    IServiceScopeFactory scopeFactory,
    ILogger<ProposalWorker> logger) : BackgroundService
{
    private readonly string _queueUrl = config["Sqs:QueueUrl"]
        ?? throw new InvalidOperationException("Sqs:QueueUrl is not configured.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ProposalWorker started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            var response = await sqsClient.ReceiveMessageAsync(new ReceiveMessageRequest
            {
                QueueUrl = _queueUrl,
                MaxNumberOfMessages = 5,
                WaitTimeSeconds = 10 // long polling
            }, stoppingToken);

            foreach (var message in response.Messages)
            {
                await ProcessMessageAsync(message, stoppingToken);
            }
        }
    }

    private async Task ProcessMessageAsync(Message message, CancellationToken ct)
    {
        try
        {
            var payload = JsonSerializer.Deserialize<SqsJobPayload>(message.Body)
                ?? throw new InvalidOperationException("Invalid message payload.");

            using var scope = scopeFactory.CreateScope();
            var repository  = scope.ServiceProvider.GetRequiredService<IProposalRepository>();
            var bankClient  = scope.ServiceProvider.GetRequiredService<IMockBankClient>();

            // Mark as processing
            var proposal = await repository.GetByExternalProtocolAsync(payload.ProposalId.ToString())
                ?? await repository.GetByIdAsync(payload.ProposalId, Guid.Empty); // fallback

            if (proposal is null)
            {
                logger.LogWarning("Proposal {Id} not found. Skipping.", payload.ProposalId);
                await DeleteMessageAsync(message.ReceiptHandle);
                return;
            }

            proposal.Status = ProposalStatus.Processing;
            await repository.UpdateAsync(proposal);
            await repository.SaveChangesAsync();

            // Call Mock Bank
            if (payload.JobType == "simulate")
                await bankClient.SimulateAsync(proposal);
            else
                await bankClient.SubmitAsync(proposal);

            // Delete message only on success (bank returned 202)
            await DeleteMessageAsync(message.ReceiptHandle);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process SQS message {MessageId}. Will retry.", message.MessageId);
            // Don't delete → SQS will redeliver after visibility timeout
        }
    }

    private Task DeleteMessageAsync(string receiptHandle) =>
        sqsClient.DeleteMessageAsync(_queueUrl, receiptHandle);

    private record SqsJobPayload(Guid ProposalId, string JobType);
}

