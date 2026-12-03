
using Serilog;
using Serilog.Formatting.Compact;

namespace JY_SGFP.Api.Configuration;

public static class LoggingConfiguration
{
    public static IHostBuilder AddStructuredLogging(
        this IHostBuilder hostBuilder)
    {
        return hostBuilder.UseSerilog((context, configuration) =>
        {
            configuration
                .MinimumLevel.Information()
                .MinimumLevel.Override(
                    "Microsoft.AspNetCore",
                    Serilog.Events.LogEventLevel.Warning)
                .MinimumLevel.Override(
                    "Microsoft.EntityFrameworkCore",
                    Serilog.Events.LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithProperty(
                    "Environment",
                    context.HostingEnvironment.EnvironmentName)
                .WriteTo.Console(new CompactJsonFormatter());
        });
    }
}
