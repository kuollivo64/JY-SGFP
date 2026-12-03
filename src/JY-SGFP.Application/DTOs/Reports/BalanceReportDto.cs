namespace JY_SGFP.Application.DTOs.Reports;

public sealed record BalanceReportDto(
    long PersonId,
    DateOnly StartDate,
    DateOnly EndDate,
    short Currency,
    string CurrencyDescription,
    decimal TotalBob,
    decimal TotalUsd,
    decimal ConvertedAmount,
    decimal TotalBalance,
    decimal? ExchangeRate,
    DateOnly? ExchangeRateDate,
    string? ExchangeRateSource,
    bool IsContingency);