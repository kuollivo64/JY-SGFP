using System.Net.Http.Json;
using System.Text.Json;
using JY_SGFP.Application.DTOs.ExchangeRates;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace JY_SGFP.Infrastructure.ExchangeRates;

public sealed class ExchangeRateProviderAdapter(
    HttpClient httpClient)
    : IExchangeRateProvider
{
    public async Task<ProviderExchangeRateDto> GetRateAsync(
        string baseCurrency,
        string targetCurrency,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint =
                $"api/rates/{baseCurrency}/{targetCurrency}/latest";

            using var response = await httpClient.GetAsync(
                endpoint,
                cancellationToken);

            response.EnsureSuccessStatusCode();

            var result = await response.Content
                .ReadFromJsonAsync<HexaRateResponse>(
                    cancellationToken: cancellationToken);

            if (result is null ||
                result.StatusCode != 200 ||
                result.Data is null)
            {
                throw new ExchangeRateProviderException(
                    "Respuesta inválida de HexaRate.");
            }

            var data = result.Data;

            if (data.Mid <= 0 ||
                data.Unit != 1 ||
                data.Timestamp == default)
            {
                throw new ExchangeRateProviderException(
                    "Cotización inválida de HexaRate.");
            }

            if (!string.Equals(
                    data.Base,
                    baseCurrency,
                    StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(
                    data.Target,
                    targetCurrency,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new ExchangeRateProviderException(
                    "Las monedas recibidas no coinciden.");
            }

            return new ProviderExchangeRateDto(
                baseCurrency,
                targetCurrency,
                data.Mid,
                data.Timestamp);
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new ExchangeRateProviderException(
                "Tiempo de espera agotado.");
        }
        catch (Exception exception)
            when (exception is HttpRequestException
                or JsonException
                or TimeoutRejectedException
                or BrokenCircuitException
                or NotSupportedException)
        {
            throw new ExchangeRateProviderException(
                "El proveedor HexaRate no está disponible.",
                exception);
        }
    }
}