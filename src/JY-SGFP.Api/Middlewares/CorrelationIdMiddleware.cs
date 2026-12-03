
using Serilog.Context;

namespace JY_SGFP.Api.Middlewares;

public sealed class CorrelationIdMiddleware(
    RequestDelegate next)
{
    private const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName]
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(correlationId) ||
            correlationId.Length > 128 ||
            !correlationId.All(
            character => char.IsLetterOrDigit(character) ||
                     character is '-' or '_' or '.'))
        {
            correlationId = Guid.NewGuid().ToString("N");
        }

        context.TraceIdentifier = correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}
