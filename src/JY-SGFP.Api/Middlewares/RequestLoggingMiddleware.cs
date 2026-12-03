
using System.Diagnostics;

namespace JY_SGFP.Api.Middlewares;

public sealed class RequestLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? "/";
        var correlationId = context.TraceIdentifier;

        context.Response.OnCompleted(() =>
        {
            stopwatch.Stop();

            logger.LogInformation(
                "Solicitud HTTP {Method} {Path} respondida con {StatusCode} en {ElapsedMilliseconds} ms. CorrelationId: {CorrelationId}",
                method,
                path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                correlationId);

            return Task.CompletedTask;
        });

        await next(context);
    }
}
