using JY_SGFP.Application.DTOs.ExchangeRates;
using JY_SGFP.Application.DTOs.Reports;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Constants;

using AppException =
    JY_SGFP.Application.Exceptions.ApplicationException;

namespace JY_SGFP.Application.Services;

public sealed class BalanceReportService(
    IPersonRepository personRepository,
    IConceptRepository conceptRepository,
    ITransactionRepository transactionRepository,
    ExchangeRateService exchangeRateService)
{
    public async Task<BalanceReportDto> GetBalanceAsync(
        long personId,
        DateOnly startDate,
        DateOnly endDate,
        short currency,
        CancellationToken cancellationToken = default)
    {
        // 1. Validar código de persona
        if (personId <= 0)
        {
            throw new AppException(
                "INVALID_PERSON_ID",
                "El código de persona no es válido.",
                ApplicationExceptionCategory.Validation);
        }

        // 2. Validar fechas
        if (startDate == default ||
            endDate == default ||
            startDate > endDate)
        {
            throw new AppException(
                "INVALID_DATE_RANGE",
                "El rango de fechas no es válido.",
                ApplicationExceptionCategory.Validation);
        }

        // 3. Verificar existencia de la persona
        var personExists =
            await personRepository.ExistsAsync(
                personId,
                cancellationToken);

        if (!personExists)
        {
            throw new AppException(
                "PERSON_NOT_FOUND",
                "La persona no existe o no se encuentra activa.",
                ApplicationExceptionCategory.NotFound);
        }

        // 4. Validar moneda soportada
        if (currency is not
            (ConceptCodes.Currency.Bob or
             ConceptCodes.Currency.Usd))
        {
            throw new AppException(
                "CURRENCY_NOT_SUPPORTED",
                "Solo se permiten Bolivianos y Dólares.",
                ApplicationExceptionCategory.BusinessRule);
        }

        // 5. Verificar disponibilidad de moneda
        var currencyExists =
            await conceptRepository.ExistsAsync(
                ConceptCodes.Currency.Prefix,
                currency,
                cancellationToken);

        if (!currencyExists)
        {
            throw new AppException(
                "CURRENCY_NOT_AVAILABLE",
                "La moneda no se encuentra disponible.",
                ApplicationExceptionCategory.BusinessRule);
        }

        // 6. Consultar ingresos agrupados por moneda
        var totals =
            await transactionRepository.GetIncomeTotalsAsync(
                personId,
                startDate,
                endDate,
                cancellationToken);

        // 7. Obtener totales originales
        var totalBob = totals
            .FirstOrDefault(x =>
                x.Currency == ConceptCodes.Currency.Bob)
            ?.Total ?? 0m;

        var totalUsd = totals
            .FirstOrDefault(x =>
                x.Currency == ConceptCodes.Currency.Usd)
            ?.Total ?? 0m;

        // 8. Determinar si requiere conversión
        var requiresConversion =
            currency == ConceptCodes.Currency.Bob
                ? totalUsd > 0m
                : totalBob > 0m;

        ExchangeRateDto? exchangeRate = null;

        // 9. Obtener tipo de cambio actual
        if (requiresConversion)
        {
            exchangeRate =
                await exchangeRateService.GetCurrentRateAsync(
                    cancellationToken);
        }

        // 10. Consolidar balance
        decimal convertedAmount;
        decimal totalBalance;
        string currencyDescription;

        if (currency == ConceptCodes.Currency.Bob)
        {
            currencyDescription = "Bolivianos";

            convertedAmount = requiresConversion
                ? totalUsd * exchangeRate!.Rate
                : 0m;

            convertedAmount = decimal.Round(
                convertedAmount,
                5,
                MidpointRounding.AwayFromZero);

            totalBalance = totalBob + convertedAmount;
        }
        else
        {
            currencyDescription = "Dólares";

            convertedAmount = requiresConversion
                ? totalBob / exchangeRate!.Rate
                : 0m;

            convertedAmount = decimal.Round(
                convertedAmount,
                5,
                MidpointRounding.AwayFromZero);

            totalBalance = totalUsd + convertedAmount;
        }

        // 11. Retornar reporte consolidado
        return new BalanceReportDto(
            personId,
            startDate,
            endDate,
            currency,
            currencyDescription,
            totalBob,
            totalUsd,
            convertedAmount,
            totalBalance,
            exchangeRate?.Rate,
            exchangeRate?.Date,
            exchangeRate?.Source,
            exchangeRate?.IsContingency ?? false);
    }
}