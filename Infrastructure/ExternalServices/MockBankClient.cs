using System.Net.Http.Json;
using desafioMyde.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace desafioMyde.Infrastructure.ExternalServices;

/// <summary>
/// HTTP client wrapper for the Mock Bank API running at port 8001.
/// After the bank processes the request (2-5s), it calls our webhook endpoint.
/// </summary>
public class MockBankClient(HttpClient httpClient, ILogger<MockBankClient> logger) : IMockBankClient
{
    public async Task SimulateAsync(Proposal proposal)
    {
        var payload = new
        {
            cpf          = proposal.Client?.Cpf ?? string.Empty,
            amount       = proposal.Amount,
            installments = proposal.Installments
        };

        var response = await httpClient.PostAsJsonAsync("/api/simular", payload);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<MockBankProtocolResponse>();
        if (result is null) throw new InvalidOperationException("Empty response from mock bank.");

        // Store protocol so we can match the incoming webhook callback
        proposal.ExternalProtocol = result.Protocol;
        logger.LogInformation("Simulation sent to mock bank. Protocol: {Protocol}", result.Protocol);
    }

    public async Task SubmitAsync(Proposal proposal)
    {
        var payload = new
        {
            protocol    = proposal.ExternalProtocol,
            client_data = new
            {
                name  = proposal.Client?.Name,
                cpf   = proposal.Client?.Cpf,
                phone = proposal.Client?.Phone
            }
        };

        var response = await httpClient.PostAsJsonAsync("/api/incluir", payload);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<MockBankProtocolResponse>();
        if (result is null) throw new InvalidOperationException("Empty response from mock bank.");

        logger.LogInformation("Proposal submitted to mock bank. Protocol: {Protocol}", result.Protocol);
    }

    public async Task<object?> ConsultAsync(string protocol)
    {
        return await httpClient.GetFromJsonAsync<object>($"/api/consultar/{protocol}");
    }

    public async Task CancelAsync(string protocol)
    {
        var response = await httpClient.PostAsync($"/api/cancelar/{protocol}", null);
        response.EnsureSuccessStatusCode();
    }

    private record MockBankProtocolResponse(string Protocol);
}

