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
/// On error the message is NOT deleted → SQS redelivers after VisibilityTimeout (60s).
/// After 3 failures the DLQ receives the message automatically (RedrivePolicy).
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
        logger.LogInformation("ProposalWorker started. Polling {Queue}", _queueUrl);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var response = await sqsClient.ReceiveMessageAsync(new ReceiveMessageRequest
                {
                    QueueUrl            = _queueUrl,
                    MaxNumberOfMessages = 5,
                    WaitTimeSeconds     = 10  // long polling — reduces cost and latency
                }, stoppingToken);

                foreach (var message in response.Messages)
                    await ProcessMessageAsync(message, stoppingToken);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error in polling loop. Retrying in 5s.");
                await Task.Delay(5_000, stoppingToken);
            }
        }
        logger.LogInformation("ProposalWorker stopped.");
    }

    private async Task ProcessMessageAsync(Message message, CancellationToken ct)
    {
        try
        {
            var payload = JsonSerializer.Deserialize<SqsJobPayload>(message.Body)
                ?? throw new InvalidOperationException("Invalid message payload.");

            logger.LogInformation(
                "Processing SQS message {MsgId} | ProposalId={Id} | Job={Job}",
                message.MessageId, payload.ProposalId, payload.JobType);

            using var scope    = scopeFactory.CreateScope();
            var repository     = scope.ServiceProvider.GetRequiredService<IProposalRepository>();
            var bankClient     = scope.ServiceProvider.GetRequiredService<IMockBankClient>();

            // Load proposal and its Client (needed by MockBankClient for CPF/name/phone)
            var proposal = await repository.GetByIdWithClientAsync(payload.ProposalId);
            if (proposal is null)
            {
                logger.LogWarning("Proposal {Id} not found — skipping.", payload.ProposalId);
                await DeleteMessageAsync(message.ReceiptHandle);  // nothing to retry
                return;
            }

            // Mark as processing
            proposal.Status    = ProposalStatus.Processing;
            proposal.UpdatedAt = DateTime.UtcNow;
            await repository.UpdateAsync(proposal);
            await repository.SaveChangesAsync();

            // Call Mock Bank asynchronously — result comes back via webhook
            if (payload.JobType == "simulate")
                await bankClient.SimulateAsync(proposal);
            else
                await bankClient.SubmitAsync(proposal);

            // Persist the ExternalProtocol that was set by SimulateAsync/SubmitAsync
            proposal.UpdatedAt = DateTime.UtcNow;
            await repository.UpdateAsync(proposal);
            await repository.SaveChangesAsync();

            // Only delete on success — bank acknowledged the request (202)
            await DeleteMessageAsync(message.ReceiptHandle);

            logger.LogInformation(
                "Proposal {Id} sent to bank. Protocol={Protocol}",
                proposal.Id, proposal.ExternalProtocol);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Failed to process SQS message {MessageId}. Message will become visible again after VisibilityTimeout.",
                message.MessageId);
            // Do NOT delete → SQS will redeliver; after maxReceiveCount=3 it goes to DLQ
        }
    }

    private Task DeleteMessageAsync(string receiptHandle) =>
        sqsClient.DeleteMessageAsync(_queueUrl, receiptHandle);

    private record SqsJobPayload(Guid ProposalId, string JobType);
}
