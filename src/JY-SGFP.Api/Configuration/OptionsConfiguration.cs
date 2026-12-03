using JY_SGFP.Infrastructure.Configuration;
namespace JY_SGFP.Api.Configuration;

public static class OptionsConfiguration
{
    public static IServiceCollection AddValidatedOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Configure(options =>
            {
                options.ConnectionString =
                    configuration["ConnectionStrings:Default"] ?? string.Empty;
            })
            .ValidateDataAnnotations()
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "Falta configurar la variable de entorno ConnectionStrings__Default.")
            .ValidateOnStart();

        services.AddOptions<ExchangeRateProviderOptions>()
            .Bind(configuration.GetSection(
                ExchangeRateProviderOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CorsOptions>()
            .Bind(configuration.GetSection(CorsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
