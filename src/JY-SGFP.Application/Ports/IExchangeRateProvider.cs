using JY_SGFP.Application.DTOs.ExchangeRates;

namespace JY_SGFP.Application.Ports;

public interface IExchangeRateProvider
{
    Task<ProviderExchangeRateDto> GetRateAsync(
        string baseCurrency,
        string targetCurrency,
        CancellationToken cancellationToken = default);
}