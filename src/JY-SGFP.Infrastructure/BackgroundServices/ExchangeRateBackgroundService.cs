using System.Globalization;
using JY_SGFP.Application.Services;
using JY_SGFP.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JY_SGFP.Infrastructure.BackgroundServices;

public sealed class ExchangeRateBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<ExchangeRateProviderOptions> options,
    TimeZoneInfo timeZone,
    ILogger<ExchangeRateBackgroundService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var refreshTime = TimeOnly.ParseExact(
            options.Value.DailyRefreshTime,
            "HH:mm",
            CultureInfo.InvariantCulture);

        while (!stoppingToken.IsCancellationRequested)
        {
            // 1. Obtener hora actual de Bolivia
            var now = TimeZoneInfo.ConvertTime(
                DateTimeOffset.UtcNow,
                timeZone);

            // 2. Calcular próxima ejecución
            var nextExecution = now.Date.Add(
                refreshTime.ToTimeSpan());

            if (nextExecution <= now.DateTime)
            {
                nextExecution = nextExecution.AddDays(1);
            }

            var nextExecutionUtc =
                TimeZoneInfo.ConvertTimeToUtc(
                    nextExecution,
                    timeZone);

            var delay = nextExecutionUtc - DateTime.UtcNow;

            if (delay < TimeSpan.Zero)
            {
                delay = TimeSpan.Zero;
            }

            logger.LogInformation(
                "Próximo respaldo del tipo de cambio: {NextExecution}",
                nextExecution.ToString("yyyy-MM-dd HH:mm:ss"));

            try
            {
                // 3. Esperar hasta el horario configurado
                await Task.Delay(delay, stoppingToken);

                // 4. Ejecutar el respaldo
                using var scope = scopeFactory.CreateScope();

                var service = scope.ServiceProvider
                    .GetRequiredService<ExchangeRateService>();

                await service.RefreshAsync(stoppingToken);

                logger.LogInformation(
                    "Verificación diaria del tipo de cambio completada.");
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    exception,
                    "No fue posible actualizar el tipo de cambio.");
            }
        }
    }
}