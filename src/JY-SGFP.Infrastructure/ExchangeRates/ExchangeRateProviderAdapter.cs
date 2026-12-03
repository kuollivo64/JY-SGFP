using System.Net.Http.Json;
using System.Text.Json;
using JY_SGFP.Application.DTOs.ExchangeRates;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace JY_SGFP.Infrastructure.ExchangeRates;

public sealed class ExchangeRateProviderAdapter(
    HttpClient httpClient,
    ILogger<ExchangeRateProviderAdapter> logger)
    : IExchangeRateProvider
{
    public async Task<ProviderExchangeRateDto> GetRateAsync(
        string baseCurrency,
        string targetCurrency,
        CancellationToken cancellationToken = default)
    {
        var endpoint =
            $"api/rates/{baseCurrency}/{targetCurrency}/latest";

        try
        {
            logger.LogInformation(
                "Consultando HexaRate. BaseUrl: {BaseUrl}. Endpoint: {Endpoint}",
                httpClient.BaseAddress,
                endpoint);

            using var response = await httpClient.GetAsync(
                endpoint,
                cancellationToken);

            logger.LogInformation(
                "Respuesta HTTP de HexaRate. StatusCode: {StatusCode}. ContentType: {ContentType}",
                (int)response.StatusCode,
                response.Content.Headers.ContentType?.MediaType);

            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content
                    .ReadAsStringAsync(cancellationToken);

                logger.LogWarning(
                    "HexaRate rechazó la solicitud. " +
                    "StatusCode: {StatusCode}. " +
                    "Server: {Server}. " +
                    "ResponseBody: {ResponseBody}",
                    (int)response.StatusCode,
                    response.Headers.Server.ToString(),
                    responseBody.Length > 2000
                        ? responseBody[..2000]
                        : responseBody);
            }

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

            logger.LogInformation(
                "Datos recibidos de HexaRate. Base: {BaseCurrency}. Target: {TargetCurrency}. Rate: {Rate}. Unit: {Unit}. Timestamp: {Timestamp}",
                data.Base,
                data.Target,
                data.Mid,
                data.Unit,
                data.Timestamp);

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

            logger.LogInformation(
                "Cotización de HexaRate obtenida correctamente.");

            return new ProviderExchangeRateDto(
                baseCurrency,
                targetCurrency,
                data.Mid,
                data.Timestamp);
        }
        catch (ExchangeRateProviderException exception)
        {
            logger.LogWarning(
                exception,
                "Error de validación en la respuesta de HexaRate. Endpoint: {Endpoint}",
                endpoint);

            throw;
        }
        catch (OperationCanceledException exception)
            when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                exception,
                "Tiempo de espera agotado consultando HexaRate. Endpoint: {Endpoint}",
                endpoint);

            throw new ExchangeRateProviderException(
                "Tiempo de espera agotado.",
                exception);
        }
        catch (Exception exception)
            when (exception is HttpRequestException
                or JsonException
                or TimeoutRejectedException
                or BrokenCircuitException
                or NotSupportedException)
        {
            logger.LogError(
                exception,
                "Error consultando HexaRate. Endpoint: {Endpoint}. ExceptionType: {ExceptionType}",
                endpoint,
                exception.GetType().Name);

            throw new ExchangeRateProviderException(
                "El proveedor HexaRate no está disponible.",
                exception);
        }
    }
}