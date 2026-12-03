using System.Diagnostics;
using System.Net;
using System.Text.Json;
using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Entities;
using JY_SGFP.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace JY_SGFP.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public sealed class ExchangeRatesTests(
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

    [Fact(DisplayName = "IT-CU4-01: Valid HexaRate JSON returns external rate")]
    public async Task
        IT_CU4_01_GetLatest_ValidHexaRateResponse_ReturnsExternalRate()
    {
        // Arrange
        fixture.Factory.ConfigureExchangeRateResponse(
            HttpStatusCode.OK,
            ValidHexaRateJson("2025-12-01T15:30:00Z"));
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/exchange-rates/latest");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetProperty("baseCurrency").GetString().ShouldBe("USD");
        data.GetProperty("targetCurrency").GetString().ShouldBe("BOB");
        data.GetProperty("rate").GetDecimal().ShouldBe(6.92m);
        data.GetProperty("date").GetString().ShouldBe("2025-12-01");
        data.GetProperty("source").GetString().ShouldBe("EXTERNAL");
        data.GetProperty("isContingency").GetBoolean().ShouldBeFalse();
        fixture.Factory.ExchangeRateRequestCount.ShouldBe(1);
        fixture.Factory.LastExchangeRateRequestUri.ShouldEndWith(
            "api/rates/USD/BOB/latest");
    }

    [Fact(DisplayName = "IT-CU4-02: HTTP 403 uses current historical rate")]
    public async Task
        IT_CU4_02_GetLatest_ForbiddenWithBackup_ReturnsHistoricalRate()
    {
        // Arrange
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await fixture.InsertExchangeRateAsync(6.91m, today);
        fixture.Factory.ConfigureExchangeRateResponse(
            HttpStatusCode.Forbidden,
            """{"error":"forbidden"}""");
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/exchange-rates/latest");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetProperty("rate").GetDecimal().ShouldBe(6.91m);
        data.GetProperty("date").GetString()
            .ShouldBe(today.ToString("yyyy-MM-dd"));
        data.GetProperty("source").GetString().ShouldBe("HISTORY");
        data.GetProperty("isContingency").GetBoolean().ShouldBeTrue();
        fixture.Factory.ExchangeRateRequestCount.ShouldBe(1);
    }

    [Fact(DisplayName = "IT-CU4-03: HTTP 500 without backup returns unavailable")]
    public async Task
        IT_CU4_03_GetLatest_ServerErrorWithoutBackup_ReturnsUnavailable()
    {
        // Arrange
        fixture.Factory.ConfigureExchangeRateResponse(
            HttpStatusCode.InternalServerError,
            """{"error":"server_error"}""",
            retryImmediately: true);
        using var client = fixture.Factory.CreateClient();
        var stopwatch = Stopwatch.StartNew();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/exchange-rates/latest");
        stopwatch.Stop();

        // Assert
        response.StatusCode.ShouldBe(
            HttpStatusCode.ServiceUnavailable);
        response.Content.Headers.ContentType?.MediaType
            .ShouldBe("application/problem+json");
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("code").GetString()
            .ShouldBe("EXCHANGE_RATE_UNAVAILABLE");
        fixture.Factory.ExchangeRateRequestCount
            .ShouldBeGreaterThan(1);
        stopwatch.Elapsed.ShouldBeLessThan(
            TimeSpan.FromSeconds(3),
            "Retry-After: 0 debe evitar esperas de backoff.");
    }

    [Fact(DisplayName = "IT-CU4-04: Duplicate daily rate is stored once")]
    public async Task
        IT_CU4_04_SaveAsync_SameDailyRateTwice_PersistsSingleRecord()
    {
        // Arrange
        var date = new DateOnly(2025, 12, 1);
        using var client = fixture.Factory.CreateClient();
        using var scope = fixture.Factory.Services.CreateScope();
        var repository = scope.ServiceProvider
            .GetRequiredService<IExchangeRateRepository>();
        var firstRate = new ExchangeRate(2, 1, 6.92m, date);
        var secondRate = new ExchangeRate(2, 1, 7.00m, date);

        // Act
        await repository.SaveAsync(firstRate);
        await repository.SaveAsync(secondRate);

        // Assert
        var count = await fixture.ScalarAsync<long>(
            """
            SELECT COUNT(*)
            FROM public.sgtca
            WHERE tcamonori = 2
              AND tcamondes = 1
              AND tcafeccam = @date;
            """,
            parameters => parameters.AddWithValue("date", date));
        var storedRate = await fixture.ScalarAsync<decimal>(
            """
            SELECT tcavalcam
            FROM public.sgtca
            WHERE tcamonori = 2
              AND tcamondes = 1
              AND tcafeccam = @date;
            """,
            parameters => parameters.AddWithValue("date", date));

        count.ShouldBe(1);
        storedRate.ShouldBe(6.92m);
        fixture.Factory.ExchangeRateRequestCount.ShouldBe(0);
    }

    private static string ValidHexaRateJson(string timestamp)
    {
        return $$"""
            {
              "status_code": 200,
              "data": {
                "base": "USD",
                "target": "BOB",
                "mid": 6.92,
                "unit": 1,
                "timestamp": "{{timestamp}}"
              }
            }
            """;
    }
}
