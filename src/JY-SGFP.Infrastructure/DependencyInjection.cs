using JY_SGFP.Application.Ports;
using JY_SGFP.Infrastructure.BackgroundServices;
using JY_SGFP.Infrastructure.Configuration;
using JY_SGFP.Infrastructure.ExchangeRates;
using JY_SGFP.Infrastructure.Persistence;
using JY_SGFP.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JY_SGFP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services)
    {
        // Base de datos PostgreSQL
        services.AddDbContext<ApplicationDbContext>(
            (serviceProvider, options) =>
            {
                var databaseOptions = serviceProvider
                    .GetRequiredService<IOptions<DatabaseOptions>>()
                    .Value;

                options.UseNpgsql(
                    databaseOptions.ConnectionString);
            });

        // Repositorio
        services.AddScoped<
            IExchangeRateRepository,
            ExchangeRateRepository>();

        // Zona horaria
        services.AddSingleton<TimeZoneInfo>(
            serviceProvider =>
            {
                var options = serviceProvider
                    .GetRequiredService<
                        IOptions<ExchangeRateProviderOptions>>()
                    .Value;

                return TimeZoneInfo.FindSystemTimeZoneById(
                    options.TimeZoneId);
            });

        // Proveedor externo HexaRate
        services.AddHttpClient<
            IExchangeRateProvider,
            ExchangeRateProviderAdapter>(
            (serviceProvider, client) =>
            {
                var options = serviceProvider
                    .GetRequiredService<
                        IOptions<ExchangeRateProviderOptions>>()
                    .Value;

                client.BaseAddress = new Uri(options.BaseUrl);

                client.Timeout = TimeSpan.FromSeconds(
                    options.TimeoutSeconds);

                // Identificación de nuestra aplicación
                client.DefaultRequestHeaders.UserAgent.ParseAdd(
                    "JY-SGFP/1.0");

                // Formato esperado de respuesta
                client.DefaultRequestHeaders.Accept.ParseAdd(
                    "application/json");
            })
            .AddStandardResilienceHandler();

        // Actualización automática
        services.AddHostedService<ExchangeRateBackgroundService>();

        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IConceptRepository, ConceptRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();

        return services;
    }
}