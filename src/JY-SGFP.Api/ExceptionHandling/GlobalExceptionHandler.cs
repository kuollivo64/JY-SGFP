using System.Text.Json;
using JY_SGFP.Api.Responses;
using JY_SGFP.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

using ApplicationException =
    JY_SGFP.Application.Exceptions.ApplicationException;

using ApplicationExceptionCategory =
    JY_SGFP.Application.Exceptions.ApplicationExceptionCategory;

namespace JY_SGFP.Api.ExceptionHandling;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, detail, code) = exception switch
        {
            ApplicationException applicationException =>
                MapApplicationException(applicationException),

            DomainException domainException =>
                (
                    422,
                    "Regla de negocio incumplida",
                    domainException.Message,
                    domainException.Code
                ),

            HttpRequestException =>
                (
                    502,
                    "Error de comunicación externa",
                    "No fue posible obtener una respuesta válida del servicio externo.",
                    "EXTERNAL_PROVIDER_ERROR"
                ),

            JsonException =>
                (
                    502,
                    "Respuesta externa inválida",
                    "No fue posible interpretar la respuesta del servicio externo.",
                    "EXTERNAL_PROVIDER_INVALID_RESPONSE"
                ),

            TimeoutException =>
                (
                    504,
                    "Tiempo de espera agotado",
                    "El servicio no respondió dentro del tiempo establecido.",
                    "EXTERNAL_PROVIDER_TIMEOUT"
                ),

            _ =>
                (
                    500,
                    "Error interno del servidor",
                    "Ha ocurrido un error inesperado. Intente nuevamente.",
                    "INTERNAL_SERVER_ERROR"
                )
        };

        var metadata = ApiResponseFactory
            .CreateMetadata(httpContext);

        logger.LogError(
            exception,
            "Error procesando la solicitud. " +
            "Código: {ErrorCode}. " +
            "TraceId: {TraceId}. " +
            "CorrelationId: {CorrelationId}",
            code,
            metadata.TraceId,
            metadata.CorrelationId
        );

        var problemDetails = ApiResponseFactory.Error(
            httpContext,
            status,
            title,
            detail,
            code
        );

        httpContext.Response.StatusCode = status;

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken
        );

        return true;
    }

    private static (
        int Status,
        string Title,
        string Detail,
        string Code) MapApplicationException(
            ApplicationException exception)
    {
        return exception.Category switch
        {
            ApplicationExceptionCategory.NotFound =>
                (
                    404,
                    "Recurso no encontrado",
                    exception.Message,
                    exception.Code
                ),

            ApplicationExceptionCategory.Validation =>
                (
                    400,
                    "Error de validación",
                    exception.Message,
                    exception.Code
                ),

            ApplicationExceptionCategory.BusinessRule =>
                (
                    422,
                    "Regla de negocio incumplida",
                    exception.Message,
                    exception.Code
                ),

            ApplicationExceptionCategory.Infrastructure =>
                (
                    503,
                    "Servicio temporalmente no disponible",
                    "No fue posible completar la operación debido a un problema de infraestructura.",
                    exception.Code
                ),

            _ =>
                (
                    500,
                    "Error interno del servidor",
                    "Ha ocurrido un error inesperado.",
                    "INTERNAL_SERVER_ERROR"
                )
        };
    }
}