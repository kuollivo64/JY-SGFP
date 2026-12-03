using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace JY_SGFP.Api.Documentation;

public sealed class OpenApiOperationTransformer
    : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var path = context.Description.RelativePath?
            .Trim('/') ?? string.Empty;

        var method = context.Description.HttpMethod?
            .ToUpperInvariant() ?? string.Empty;

        switch (method, path)
        {
            case ("POST", "api/v1/incomes"):
                ConfigureCreateIncome(operation);
                break;

            case ("GET", "api/v1/transactions"):
                ConfigureTransactionHistory(operation);
                break;

            case ("GET", "api/v1/transactions/{id}"):
                ConfigureTransactionDetail(operation);
                break;

            case ("GET", "api/v1/exchange-rates/latest"):
                ConfigureExchangeRate(operation);
                break;

            case ("GET", "api/v1/reports/balance"):
                ConfigureBalanceReport(operation);
                break;

            default:
                return Task.CompletedTask;
        }

        ConfigureErrors(operation, path);

        return Task.CompletedTask;
    }

    // CU1
    private static void ConfigureCreateIncome(
        OpenApiOperation operation)
    {
        operation.Summary = "Registrar un ingreso";

        operation.Description = """
            Registra un nuevo ingreso asociado a una persona activa.

            El sistema genera automáticamente un identificador único.

            Reglas:
            - personId: identificador de la persona.
            - amount: monto positivo, máximo 5 decimales.
            - description: descripción del ingreso.
            - receivedDate: fecha en formato YYYY-MM-DD.
            - origin: origen del ingreso.
            - currency: 1 = BOB, 2 = USD.

            El ingreso se registra en su moneda original,
            sin realizar conversiones monetarias.
            """;

        if (operation.RequestBody is OpenApiRequestBody requestBody)
        {
            requestBody.Description =
                "Información necesaria para registrar un ingreso.";

            if (requestBody.Content is not null &&
                requestBody.Content.TryGetValue(
                    "application/json", out var mediaType))
            {
                mediaType.Example =
                    OpenApiExamples.CreateIncomeRequest();
            }
        }

        SetResponse(
            operation,
            "201",
            "Ingreso registrado correctamente.",
            OpenApiExamples.IncomeCreated());
    }

    // CU2
    private static void ConfigureTransactionHistory(
        OpenApiOperation operation)
    {
        operation.Summary =
            "Consultar historial de transacciones";

        operation.Description = """
            Obtiene las transacciones activas de una persona.

            Por defecto, devuelve únicamente los ingresos.

            Tipos de transacción:
            - 1: Ingreso.
            - 2: Egreso.

            Los resultados se ordenan por fecha de recepción
            e identificador de forma descendente.
            """;

        SetParameter(
            operation,
            "personId",
            "Identificador único de la persona.",
            JsonValue.Create(1)!);

        SetParameter(
            operation,
            "transactionType",
            "Tipo de transacción. 1 = Ingreso, 2 = Egreso. " +
            "Valor predeterminado: 1.",
            JsonValue.Create(1)!);

        SetResponse(
            operation,
            "200",
            "Historial obtenido correctamente.",
            OpenApiExamples.TransactionHistory());
    }

    // CU3
    private static void ConfigureTransactionDetail(
        OpenApiOperation operation)
    {
        operation.Summary =
            "Consultar una transacción específica";

        operation.Description = """
            Obtiene el detalle de una transacción activa
            mediante su identificador único.

            No requiere el identificador de persona
            ni el tipo de transacción como parámetros.
            """;

        SetParameter(
            operation,
            "id",
            "Identificador único de la transacción.",
            JsonValue.Create(9)!);

        SetResponse(
            operation,
            "200",
            "Transacción obtenida correctamente.",
            OpenApiExamples.TransactionDetail());
    }

    // CU4
    private static void ConfigureExchangeRate(
        OpenApiOperation operation)
    {
        operation.Summary =
            "Consultar el tipo de cambio actual";

        operation.Description = """
            Obtiene la última cotización disponible de USD a BOB.

            La fuente principal es el proveedor externo HexaRate.

            Si el proveedor no está disponible o devuelve
            una respuesta inválida, se utiliza la contingencia
            almacenada en PostgreSQL.

            Fuentes:
            - EXTERNAL: proveedor externo.
            - HISTORY: respaldo de base de datos.

            La fecha retornada corresponde a la cotización
            utilizada, no necesariamente al día calendario actual.

            Si ninguna fuente proporciona una cotización válida,
            se retorna HTTP 503.
            """;

        SetResponse(
            operation,
            "200",
            "Tipo de cambio obtenido correctamente.",
            OpenApiExamples.ExchangeRate());

        // Ejemplos alternativos de respuesta exitosa.
        if (operation.Responses is not null &&
            operation.Responses.TryGetValue(
                "200", out var response) &&
            response is OpenApiResponse openApiResponse &&
            openApiResponse.Content is not null &&
            openApiResponse.Content.TryGetValue(
                "application/json", out var mediaType))
        {
            mediaType.Example = null;

            mediaType.Examples =
                new Dictionary<string, IOpenApiExample>
                {
                    ["external"] = new OpenApiExample
                    {
                        Summary = "Cotización externa",
                        Value = OpenApiExamples.ExchangeRate()
                    },
                    ["contingency"] = new OpenApiExample
                    {
                        Summary = "Cotización de contingencia",
                        Value = OpenApiExamples
                            .ExchangeRateContingency()
                    }
                };
        }
    }

    // CU5
    private static void ConfigureBalanceReport(
        OpenApiOperation operation)
    {
        operation.Summary =
            "Obtener balance consolidado de ingresos";

        operation.Description = """
            Calcula el total de ingresos activos de una persona
            dentro de un rango de fechas inclusivo.

            Los ingresos se consolidan en la moneda solicitada.

            Monedas:
            - 1: Bolivianos (BOB).
            - 2: Dólares estadounidenses (USD).

            Conversión:
            - USD a BOB: multiplicación por el tipo de cambio.
            - BOB a USD: división por el tipo de cambio.

            Se utiliza la última cotización disponible,
            independientemente del rango de fechas solicitado.

            Si no se requiere conversión monetaria,
            no se consulta el proveedor de cotización.

            Si no existen ingresos, el balance es cero.
            """;

        SetParameter(
            operation,
            "personId",
            "Identificador único de la persona.",
            JsonValue.Create(1)!);

        SetParameter(
            operation,
            "startDate",
            "Fecha inicial inclusiva. Formato YYYY-MM-DD.",
            JsonValue.Create("2026-12-01")!);

        SetParameter(
            operation,
            "endDate",
            "Fecha final inclusiva. Formato YYYY-MM-DD.",
            JsonValue.Create("2026-12-31")!);

        SetParameter(
            operation,
            "currency",
            "Moneda del balance. 1 = BOB, 2 = USD.",
            JsonValue.Create(1)!);

        SetResponse(
            operation,
            "200",
            "Balance consolidado obtenido correctamente.",
            OpenApiExamples.BalanceReport());
    }

    // Configuración de parámetros.
    private static void SetParameter(
        OpenApiOperation operation,
        string name,
        string description,
        JsonNode example)
    {
        if (operation.Parameters is null)
            return;

        var parameter = operation.Parameters
            .OfType<OpenApiParameter>()
            .FirstOrDefault(x =>
                string.Equals(
                    x.Name,
                    name,
                    StringComparison.OrdinalIgnoreCase));

        if (parameter is null)
            return;

        parameter.Description = description;
        parameter.Example = example;
    }

    // Configuración de respuestas existentes.
    private static void SetResponse(
        OpenApiOperation operation,
        string statusCode,
        string description,
        JsonNode example,
        string contentType = "application/json")
    {
        if (operation.Responses is null ||
            !operation.Responses.TryGetValue(
                statusCode, out var response) ||
            response is not OpenApiResponse openApiResponse)
        {
            return;
        }

        openApiResponse.Description = description;

        if (openApiResponse.Content is not null &&
            openApiResponse.Content.TryGetValue(
                contentType, out var mediaType))
        {
            mediaType.Example = example;
        }
    }

    // Configuración de errores.
    private static void ConfigureErrors(
        OpenApiOperation operation,
        string path)
    {
        var instance = "/" + path.Replace("{id}", "9");

        var isTransactionDetail =
            path == "api/v1/transactions/{id}";

        var isBalanceReport =
            path == "api/v1/reports/balance";

        var isCreateIncome =
            path == "api/v1/incomes";

        var validationCode = isTransactionDetail
            ? "INVALID_TRANSACTION_ID"
            : isBalanceReport
                ? "INVALID_DATE_RANGE"
                : isCreateIncome
                    ? "INVALID_AMOUNT"
                    : "INVALID_PERSON_ID";

        var validationDetail = isTransactionDetail
            ? "El identificador de la transacción no es válido."
            : isBalanceReport
                ? "El rango de fechas no es válido."
                : isCreateIncome
                    ? "El monto del ingreso no es válido."
                    : "El código de persona no es válido.";

        SetResponse(
            operation,
            "400",
            "Parámetros o datos de entrada inválidos.",
            OpenApiExamples.Error(
                400,
                "Bad Request",
                validationCode,
                validationDetail,
                instance),
            "application/problem+json");

        SetResponse(
            operation,
            "404",
            "El recurso solicitado no existe.",
            OpenApiExamples.Error(
                404,
                "Not Found",
                isTransactionDetail
                    ? "TRANSACTION_NOT_FOUND"
                    : "PERSON_NOT_FOUND",
                isTransactionDetail
                    ? "No se encontró la transacción solicitada."
                    : "La persona no existe o no se encuentra activa.",
                instance),
            "application/problem+json");

        var isHistory = path == "api/v1/transactions";

        SetResponse(
            operation,
            "422",
            "Incumplimiento de una regla de negocio.",
            OpenApiExamples.Error(
                422,
                "Unprocessable Entity",
                isHistory
                    ? "TRANSACTION_TYPE_NOT_SUPPORTED"
                    : "CURRENCY_NOT_SUPPORTED",
                isHistory
                    ? "El tipo de transacción no está soportado."
                    : "Solo se permiten Bolivianos y Dólares.",
                instance),
            "application/problem+json");

        SetResponse(
            operation,
            "503",
            "Servicio de cotización no disponible.",
            OpenApiExamples.Error(
                503,
                "Service Unavailable",
                "EXCHANGE_RATE_UNAVAILABLE",
                "No existe una cotización disponible.",
                instance),
            "application/problem+json");

        SetResponse(
            operation,
            "500",
            "Error interno del servidor.",
            OpenApiExamples.Error(
                500,
                "Internal Server Error",
                "INTERNAL_SERVER_ERROR",
                "Ocurrió un error interno en el servidor.",
                instance),
            "application/problem+json");
    }
}