
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace JY_SGFP.Api.HealthChecks;

public sealed class PostgreSqlHealthCheck(
    IConfiguration configuration) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var connectionString =
            configuration.GetConnectionString("Default");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return HealthCheckResult.Unhealthy(
                "La conexión a PostgreSQL no está configurada.");
        }

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(
                connectionString)
            {
                Timeout = 3
            };

            await using var connection =
                new NpgsqlConnection(builder.ConnectionString);

            await connection.OpenAsync(cancellationToken);

            await using var command =
                new NpgsqlCommand("SELECT 1", connection);

            await command.ExecuteScalarAsync(cancellationToken);

            return HealthCheckResult.Healthy(
                "La conexión con PostgreSQL está disponible.");
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                "No fue posible establecer conexión con PostgreSQL.",
                exception);
        }
    }
}
