
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace JY_SGFP.Api.HealthChecks;

public sealed class ExchangeRateProviderHealthCheck : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            HealthCheckResult.Degraded(
                "La verificación del proveedor de tipo de cambio está pendiente de implementación."));
    }
}
