namespace JY_SGFP.Application.DTOs.ExchangeRates;

public sealed record ProviderExchangeRateDto(
    string BaseCurrency,
    string TargetCurrency,
    decimal Rate,
    DateTimeOffset Timestamp
);