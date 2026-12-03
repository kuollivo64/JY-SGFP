
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace JY_SGFP.Api.Configuration;

public static class TelemetryConfiguration
{
    public static IServiceCollection AddApplicationTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var exporterSetting = configuration["OpenTelemetry:Exporter"];

        var enableConsoleExporter =
            string.Equals(
                exporterSetting,
                "Console",
                StringComparison.OrdinalIgnoreCase) ||
            (string.IsNullOrWhiteSpace(exporterSetting) &&
                    environment.IsDevelopment());

        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .SetResourceBuilder(
                        OpenTelemetry.Resources.ResourceBuilder
                            .CreateDefault()
                            .AddService("JY-SGFP.Api"))
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddEntityFrameworkCoreInstrumentation();

                if (enableConsoleExporter)
                {
                    tracing.AddConsoleExporter();
                }
            });

        return services;
    }
}
