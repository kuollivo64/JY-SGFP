using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Shouldly;
using Testcontainers.PostgreSql;
using Xunit;

namespace JY_SGFP.IntegrationTests;

public sealed class PostgreSqlIntegrationTests
{
    [Fact]
    public async Task Readiness_ShouldReturnOk_WhenDatabaseIsAvailable()
    {
        await using var postgres =
            new PostgreSqlBuilder("postgres:18-alpine")
                .WithDatabase("jy_sgfp_test")
                .WithUsername("test_user")
                .WithPassword("test_password")
                .Build();

        await postgres.StartAsync();

        await using var factory =
            new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.UseEnvironment("Testing");

                    builder.ConfigureAppConfiguration(
                        (_, configuration) =>
                        {
                            configuration.AddInMemoryCollection(
                                new Dictionary<string, string?>
                                {
                                    ["ConnectionStrings:Default"] =
                                        postgres.GetConnectionString(),

                                    ["OpenTelemetry:Exporter"] =
                                        "None"
                                });
                        });
                });

        using var client = factory.CreateClient();

        using var response =
            await client.GetAsync("/health/ready");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        response.Headers.Contains("X-Correlation-Id")
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Readiness_ShouldReturnUnavailable_WhenDatabaseIsDown()
    {
        await using var factory =
            new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.UseEnvironment("Testing");

                    builder.ConfigureAppConfiguration(
                        (_, configuration) =>
                        {
                            configuration.AddInMemoryCollection(
                                new Dictionary<string, string?>
                                {
                                    ["ConnectionStrings:Default"] =
                                        "Host=127.0.0.1;Port=1;" +
                                        "Database=unavailable;" +
                                        "Username=test;" +
                                        "Password=test;Timeout=3",

                                    ["OpenTelemetry:Exporter"] =
                                        "None"
                                });
                        });
                });

        using var client = factory.CreateClient();

        using var response =
            await client.GetAsync("/health/ready");

        response.StatusCode.ShouldBe(
            HttpStatusCode.ServiceUnavailable);
    }
}