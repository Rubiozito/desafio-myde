namespace desafioMyde.Modules.Webhooks.DTOs;

public record BankCallbackRequest(
    string Protocol,
    string Event,
    string Status,
    BankCallbackData? Data
);

public record BankCallbackData(
    decimal? InterestRate,
    decimal? InstallmentValue,
    decimal? TotalAmount,
    decimal? ApprovedAmount
);

