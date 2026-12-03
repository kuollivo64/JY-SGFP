using JY_SGFP.Api.Responses;

namespace JY_SGFP.Api.Configuration;

public static class StatusCodeConfiguration
{
    public static WebApplication UseApplicationStatusCodes(
        this WebApplication app)
    {
        app.UseStatusCodePages(async context =>
        {
            var httpContext = context.HttpContext;

            var status = httpContext.Response.StatusCode;

            var (title, detail, code) = status switch
            {
                400 => (
                    "Solicitud incorrecta",
                    "La solicitud contiene datos inválidos.",
                    "BAD_REQUEST"
                ),

                401 => (
                    "No autenticado",
                    "Debe autenticarse para acceder al recurso.",
                    "UNAUTHORIZED"
                ),

                403 => (
                    "Acceso denegado",
                    "No tiene permisos para acceder al recurso.",
                    "FORBIDDEN"
                ),

                404 => (
                    "Recurso no encontrado",
                    "La ruta solicitada no existe.",
                    "RESOURCE_NOT_FOUND"
                ),

                405 => (
                    "Método no permitido",
                    "El método HTTP no está permitido.",
                    "METHOD_NOT_ALLOWED"
                ),

                409 => (
                    "Conflicto",
                    "La operación presenta un conflicto.",
                    "RESOURCE_CONFLICT"
                ),

                422 => (
                    "Regla de negocio incumplida",
                    "No fue posible procesar la operación.",
                    "BUSINESS_RULE_VIOLATION"
                ),

                429 => (
                    "Demasiadas solicitudes",
                    "Intente nuevamente más tarde.",
                    "TOO_MANY_REQUESTS"
                ),

                500 => (
                    "Error interno del servidor",
                    "Ha ocurrido un error inesperado.",
                    "INTERNAL_SERVER_ERROR"
                ),

                503 => (
                    "Servicio no disponible",
                    "El servicio no está disponible temporalmente.",
                    "SERVICE_UNAVAILABLE"
                ),

                _ => (
                    "Error HTTP",
                    "No fue posible procesar la solicitud.",
                    $"HTTP_{status}"
                )
            };

            var problemDetails = ApiResponseFactory.Error(
                httpContext,
                status,
                title,
                detail,
                code
            );

            await httpContext.Response.WriteAsJsonAsync(
                problemDetails,
                options: null,
                contentType: "application/problem+json",
                cancellationToken: httpContext.RequestAborted
            );
        });

        return app;
    }
}