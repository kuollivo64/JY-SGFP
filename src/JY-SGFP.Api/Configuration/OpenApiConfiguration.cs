using JY_SGFP.Api.Documentation;
using Microsoft.OpenApi;

namespace JY_SGFP.Api.Configuration;

public static class OpenApiConfiguration
{
    public static IServiceCollection AddApplicationOpenApi(
        this IServiceCollection services)
    {
        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer(
                (document, context, cancellationToken) =>
                {
                    document.Info = new OpenApiInfo
                    {
                        Title = "JY-SGFP API",
                        Version = "v1",
                        Description = """
                            API del Sistema de Gestión
                            Financiera Personal.

                            ## Funcionalidades

                            - Registro de ingresos.
                            - Consulta de historial de transacciones.
                            - Consulta de transacciones específicas.
                            - Consulta de tipo de cambio USD/BOB.
                            - Reporte de balance consolidado.

                            ## Monedas

                            | Código | Moneda |
                            |--------|--------|
                            | 1 | Bolivianos (BOB) |
                            | 2 | Dólares (USD) |

                            ## Tipos de transacción

                            | Código | Descripción |
                            |--------|-------------|
                            | 1 | Ingreso |
                            | 2 | Egreso |

                            ## Formato de fechas

                            Las fechas utilizan el formato YYYY-MM-DD.

                            ## Respuestas

                            Las respuestas exitosas utilizan ApiResponse.

                            Las respuestas de error utilizan ProblemDetails.

                            Ambas incluyen metadatos de trazabilidad,
                            identificador de correlación y fecha de respuesta.

                            ## Tipo de cambio

                            Se consulta primero el proveedor externo.
                            PostgreSQL se utiliza únicamente como contingencia.

                            Los ejemplos de esta documentación son
                            ilustrativos y no representan datos en tiempo real.
                            """
                    };

                    return Task.CompletedTask;
                });

            options.AddOperationTransformer<
                OpenApiOperationTransformer>();
        });

        return services;
    }
}