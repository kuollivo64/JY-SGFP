using JY_SGFP.Domain.Entities;

namespace JY_SGFP.Application.Ports;

public interface IExchangeRateRepository
{
    Task<ExchangeRate?> GetByDateAsync(
        short baseCurrency,
        short targetCurrency,
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        ExchangeRate exchangeRate,
        CancellationToken cancellationToken = default);
}