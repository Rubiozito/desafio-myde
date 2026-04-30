using desafioMyde.Domain.Entities;

namespace desafioMyde.Infrastructure.ExternalServices;

public interface IMockBankClient
{
    Task SimulateAsync(Proposal proposal);
    Task SubmitAsync(Proposal proposal);
    Task<object?> ConsultAsync(string protocol);
    Task CancelAsync(string protocol);
}

