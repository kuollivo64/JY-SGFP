
using JY_SGFP.Api.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace JY_SGFP.Api.Configuration;

public static class HealthCheckConfiguration
{
    public static IServiceCollection AddApplicationHealthChecks(
        this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<PostgreSqlHealthCheck>(
                "postgresql",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"])
            .AddCheck<ExchangeRateProviderHealthCheck>(
                "exchange-rate-provider",
                failureStatus: HealthStatus.Degraded,
                tags: ["ready"]);

        return services;
    }

    public static WebApplication MapApplicationHealthChecks(
        this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false
        });

        var readinessOptions = new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status200OK,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
            }
        };

        app.MapHealthChecks("/health/ready", readinessOptions);
        app.MapHealthChecks("/health", readinessOptions);

        return app;
    }
}
