using System.Net;
using System.Text.Json;
using JY_SGFP.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shouldly;

namespace JY_SGFP.IntegrationTests.Common;

[Collection(PostgreSqlCollection.Name)]
public sealed class ApiTests(
    PostgreSqlFixture fixture)
    : IAsyncLifetime
{
    public Task InitializeAsync()
    {
        return fixture.ResetDatabaseAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "IT-COM-01: Unknown route returns current Problem Details")]
    public async Task
        IT_COM_01_UnknownRoute_ReturnsCurrentProblemDetails()
    {
        // Arrange
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/inexistente");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType
            .ShouldBe("application/problem+json");
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var problem = document.RootElement;

        problem.GetProperty("status").GetInt32().ShouldBe(404);
        problem.GetProperty("code").GetString()
            .ShouldBe("RESOURCE_NOT_FOUND");
        problem.GetProperty("success").GetBoolean().ShouldBeFalse();
        problem.GetProperty("instance").GetString()
            .ShouldBe("/api/v1/inexistente");
        problem.TryGetProperty("type", out _).ShouldBeTrue();
        problem.TryGetProperty("title", out _).ShouldBeTrue();
        problem.TryGetProperty("detail", out _).ShouldBeTrue();

        var metadata = problem.GetProperty("metadata");
        metadata.GetProperty("traceId").GetString()
            .ShouldNotBeNullOrWhiteSpace();
        metadata.GetProperty("correlationId").GetString()
            .ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "IT-COM-02: Valid CorrelationId is preserved")]
    public async Task
        IT_COM_02_ValidCorrelationId_IsPreserved()
    {
        // Arrange
        const string expectedCorrelationId = "JY-SGFP-IT-001";
        using var client = fixture.Factory.CreateClient();
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/health/live");
        request.Headers.Add(
            "X-Correlation-Id",
            expectedCorrelationId);

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.GetValues("X-Correlation-Id")
            .Single().ShouldBe(expectedCorrelationId);
    }

    [Fact(DisplayName = "IT-COM-03: OpenAPI documents five functional operations")]
    public async Task
        IT_COM_03_OpenApi_DocumentsFiveFunctionalOperations()
    {
        // Arrange
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/openapi/v1.json");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");

        paths.GetProperty("/api/v1/incomes")
            .TryGetProperty("post", out _).ShouldBeTrue();
        paths.GetProperty("/api/v1/transactions")
            .TryGetProperty("get", out _).ShouldBeTrue();
        paths.GetProperty("/api/v1/transactions/{id}")
            .TryGetProperty("get", out _).ShouldBeTrue();
        paths.GetProperty("/api/v1/exchange-rates/latest")
            .TryGetProperty("get", out _).ShouldBeTrue();
        paths.GetProperty("/api/v1/reports/balance")
            .TryGetProperty("get", out _).ShouldBeTrue();
    }

    [Fact(DisplayName = "IT-COM-04: Readiness reports healthy PostgreSQL")]
    public async Task
        IT_COM_04_Readiness_WithAvailablePostgreSql_ReturnsOk()
    {
        // Arrange
        using var client = fixture.Factory.CreateClient();
        var healthCheckService = fixture.Factory.Services
            .GetRequiredService<HealthCheckService>();

        // Act
        using var response = await client.GetAsync(
            "/health/ready");
        var postgresReport = await healthCheckService.CheckHealthAsync(
            registration => registration.Name == "postgresql");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        postgresReport.Entries["postgresql"].Status
            .ShouldBe(HealthStatus.Healthy);
        (await response.Content.ReadAsStringAsync())
            .ShouldBe("Degraded");
    }
}
