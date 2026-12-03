using JY_SGFP.Application.DTOs.ExchangeRates;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Entities;

using AppException =
    JY_SGFP.Application.Exceptions.ApplicationException;

namespace JY_SGFP.Application.Services;

public sealed class ExchangeRateService(
    IExchangeRateProvider exchangeRateProvider,
    IExchangeRateRepository exchangeRateRepository,
    TimeZoneInfo timeZone)
{
    private const short Usd = 2;
    private const short Bob = 1;

    private DateOnly GetToday()
    {
        var localTime = TimeZoneInfo.ConvertTime(
            DateTimeOffset.UtcNow,
            timeZone);

        return DateOnly.FromDateTime(localTime.DateTime);
    }

    public async Task<ExchangeRateDto> GetCurrentRateAsync(
        CancellationToken cancellationToken = default)
    {
        // Primera línea: proveedor externo
        try
        {
            var external =
                await exchangeRateProvider.GetRateAsync(
                    "USD",
                    "BOB",
                    cancellationToken);

            var localTimestamp = TimeZoneInfo.ConvertTime(
                external.Timestamp,
                timeZone);

            var rateDate = DateOnly.FromDateTime(
                localTimestamp.DateTime);

            //if (rateDate != GetToday())
            //{
            //    throw new ExchangeRateProviderException(
            //        "La cotización no corresponde al día actual.");
            //}

            var rate = decimal.Round(
                external.Rate,
                5,
                MidpointRounding.AwayFromZero);

            if (rate <= 0 || rate > 999999999.99999m)
            {
                throw new ExchangeRateProviderException(
                    "El tipo de cambio recibido no es válido.");
            }

            return new ExchangeRateDto(
                "USD",
                "BOB",
                rate,
                rateDate,
                "EXTERNAL",
                false);
        }
        catch (ExchangeRateProviderException)
        {
            // Segunda línea: contingencia
            return await GetContingencyRateAsync(
                cancellationToken);
        }
    }

    private async Task<ExchangeRateDto> GetContingencyRateAsync(
        CancellationToken cancellationToken)
    {
        var today = GetToday();

        // Buscar respaldo del día actual
        var exchangeRate =
            await exchangeRateRepository.GetByDateAsync(
                Usd,
                Bob,
                today,
                cancellationToken);

        //// Si no existe, buscar respaldo del día anterior
        //exchangeRate ??=
        //    await exchangeRateRepository.GetByDateAsync(
        //        Usd,
        //        Bob,
        //        today.AddDays(-1),
        //        cancellationToken);

        if (exchangeRate is null)
        {
            throw new AppException(
                "EXCHANGE_RATE_UNAVAILABLE",
                "No existe una cotización disponible.",
                ApplicationExceptionCategory.Infrastructure);
        }

        return new ExchangeRateDto(
            "USD",
            "BOB",
            exchangeRate.Rate,
            exchangeRate.Date,
            "HISTORY",
            true);
    }

    public async Task RefreshAsync(
        CancellationToken cancellationToken = default)
    {
        var today = GetToday();

        var existing =
            await exchangeRateRepository.GetByDateAsync(
                Usd,
                Bob,
                today,
                cancellationToken);

        if (existing is not null)
        {
            return;
        }

        var external =
            await exchangeRateProvider.GetRateAsync(
                "USD",
                "BOB",
                cancellationToken);

        var localTimestamp = TimeZoneInfo.ConvertTime(
            external.Timestamp,
            timeZone);

        var rateDate = DateOnly.FromDateTime(
            localTimestamp.DateTime);

        if (rateDate != GetToday())
        {
            throw new ExchangeRateProviderException(
                "La cotización recibida no corresponde al día actual.");
        }

        var rate = decimal.Round(
            external.Rate,
            5,
            MidpointRounding.AwayFromZero);

        if (rate <= 0 || rate > 999999999.99999m)
        {
            throw new ExchangeRateProviderException(
                "El tipo de cambio recibido no es válido.");
        }

        var exchangeRate = new ExchangeRate(
            Usd,
            Bob,
            rate,
            rateDate);

        await exchangeRateRepository.SaveAsync(
            exchangeRate,
            cancellationToken);
    }
}