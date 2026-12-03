namespace JY_SGFP.Application.DTOs.ExchangeRates;

public sealed record ExchangeRateDto(
    string BaseCurrency,
    string TargetCurrency,
    decimal Rate,
    DateOnly Date,
    string Source,
    bool IsContingency
);