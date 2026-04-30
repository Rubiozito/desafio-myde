using desafioMyde.Modules.Webhooks.DTOs;

namespace desafioMyde.Modules.Webhooks.Services;

public interface IWebhookService
{
    Task ProcessBankCallbackAsync(BankCallbackRequest payload);
}

