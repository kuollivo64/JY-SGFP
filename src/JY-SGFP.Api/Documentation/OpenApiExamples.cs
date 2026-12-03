using System.Text.Json;
using System.Text.Json.Nodes;

namespace JY_SGFP.Api.Documentation;

public static class OpenApiExamples
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private static object Metadata => new
    {
        timestamp = "2026-12-03T15:00:00Z",
        traceId = "4bf92f3577b34da6a3ce929d0e0e4736",
        correlationId = "550e8400-e29b-41d4-a716-446655440000"
    };

    private static JsonNode ToJson(object value)
    {
        return JsonSerializer.SerializeToNode(
            value, JsonOptions)!;
    }

    private static JsonNode Success(
        int status,
        string code,
        string message,
        object data)
    {
        return ToJson(new
        {
            success = true,
            status,
            code,
            message,
            data,
            metadata = Metadata
        });
    }

    // CU1: Solicitud de registro de ingreso.
    public static JsonNode CreateIncomeRequest()
    {
        return ToJson(new
        {
            personId = 1,
            amount = 6500.50m,
            description = "Sueldo mensual",
            receivedDate = "2026-12-03",
            origin = "Sueldo",
            currency = 1
        });
    }

    // CU1: Respuesta de registro de ingreso.
    public static JsonNode IncomeCreated()
    {
        return Success(
            201,
            "INCOME_CREATED",
            "Ingreso registrado correctamente.",
            new
            {
                id = 9,
                personId = 1,
                amount = 6500.50m,
                description = "Sueldo mensual",
                receivedDate = "2026-12-03",
                origin = "Sueldo",
                currency = 1
            });
    }

    private static object TransactionData => new
    {
        id = 9,
        personId = 1,
        amount = 6500.50m,
        description = "Sueldo mensual",
        receivedDate = "2026-12-03",
        origin = "Sueldo",
        currency = 1,
        currencyDescription = "Bolivianos",
        transactionType = 1,
        transactionTypeDescription = "Ingreso",
        createdAt = "2026-12-03T15:00:00Z"
    };

    // CU2: Historial de transacciones.
    public static JsonNode TransactionHistory()
    {
        return Success(
            200,
            "TRANSACTION_HISTORY_RETRIEVED",
            "Historial de transacciones obtenido correctamente.",
            new[]
            {
                TransactionData
            });
    }

    // CU3: Consulta de transacción específica.
    public static JsonNode TransactionDetail()
    {
        return Success(
            200,
            "TRANSACTION_RETRIEVED",
            "Transacción obtenida correctamente.",
            TransactionData);
    }

    // CU4: Cotización externa.
    public static JsonNode ExchangeRate()
    {
        return Success(
            200,
            "EXCHANGE_RATE_RETRIEVED",
            "Tipo de cambio obtenido correctamente.",
            new
            {
                baseCurrency = "USD",
                targetCurrency = "BOB",
                rate = 11.93500m,
                date = "2026-12-03",
                source = "EXTERNAL",
                isContingency = false
            });
    }

    // CU4: Cotización de contingencia.
    public static JsonNode ExchangeRateContingency()
    {
        return Success(
            200,
            "EXCHANGE_RATE_CONTINGENCY",
            "Se utiliza la cotización de respaldo.",
            new
            {
                baseCurrency = "USD",
                targetCurrency = "BOB",
                rate = 11.93500m,
                date = "2026-12-02",
                source = "HISTORY",
                isContingency = true
            });
    }

    // CU5: Balance consolidado en BOB.
    public static JsonNode BalanceReport()
    {
        return Success(
            200,
            "BALANCE_REPORT_RETRIEVED",
            "Balance consolidado obtenido correctamente.",
            new
            {
                personId = 1,
                startDate = "2026-12-01",
                endDate = "2026-12-31",
                currency = 1,
                currencyDescription = "Bolivianos",
                totalBob = 6500.50m,
                totalUsd = 100m,
                convertedAmount = 1193.50m,
                totalBalance = 7694.00m,
                exchangeRate = 11.93500m,
                exchangeRateDate = "2026-12-03",
                exchangeRateSource = "EXTERNAL",
                isContingency = false
            });
    }

    // Respuestas de error.
    public static JsonNode Error(
        int status,
        string title,
        string code,
        string detail,
        string instance)
    {
        return ToJson(new
        {
            type = "about:blank",
            title,
            status,
            detail,
            instance,
            success = false,
            code,
            metadata = Metadata
        });
    }
}