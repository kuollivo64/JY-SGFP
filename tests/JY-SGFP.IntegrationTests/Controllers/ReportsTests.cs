using System.Net;
using System.Text.Json;
using JY_SGFP.IntegrationTests.Fixtures;
using Shouldly;

namespace JY_SGFP.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public sealed class ReportsTests(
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

    [Fact(DisplayName = "IT-CU5-01: December balance in BOB is 5692")]
    public async Task
        IT_CU5_01_GetBalance_DecemberInBob_Returns5692()
    {
        // Arrange
        var carlaId = await fixture.InsertPersonAsync(
            "Carla",
            "Gutiérrez");
        await fixture.InsertTransactionAsync(
            carlaId, 3000m, 1, 1, "Ingreso BOB 1", "Cliente",
            new DateOnly(2025, 12, 1));
        await fixture.InsertTransactionAsync(
            carlaId, 100m, 2, 1, "Ingreso USD", "Cliente",
            new DateOnly(2025, 12, 15));
        await fixture.InsertTransactionAsync(
            carlaId, 2000m, 1, 1, "Ingreso BOB 2", "Cliente",
            new DateOnly(2025, 12, 31));
        fixture.Factory.ConfigureExchangeRateResponse(
            HttpStatusCode.OK,
            ValidHexaRateJson());
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/reports/balance" +
            $"?personId={carlaId}" +
            "&startDate=2025-12-01" +
            "&endDate=2025-12-31" +
            "&currency=1");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetProperty("totalBob").GetDecimal().ShouldBe(5000m);
        data.GetProperty("totalUsd").GetDecimal().ShouldBe(100m);
        data.GetProperty("convertedAmount").GetDecimal().ShouldBe(692m);
        data.GetProperty("totalBalance").GetDecimal().ShouldBe(5692m);
        data.GetProperty("currency").GetInt16().ShouldBe((short)1);
        data.GetProperty("exchangeRate").GetDecimal().ShouldBe(6.92m);
        fixture.Factory.ExchangeRateRequestCount.ShouldBe(1);
    }

    [Fact(DisplayName = "IT-CU5-02: Quarterly balance in USD is 1350")]
    public async Task
        IT_CU5_02_GetBalance_LastQuarterInUsd_Returns1350()
    {
        // Arrange
        var robertoId = await fixture.InsertPersonAsync(
            "Roberto",
            "Suárez");
        await fixture.InsertTransactionAsync(
            robertoId, 6920m, 1, 1, "Ingreso BOB", "Cliente",
            new DateOnly(2025, 10, 1));
        await fixture.InsertTransactionAsync(
            robertoId, 200m, 2, 1, "Ingreso USD 1", "Cliente",
            new DateOnly(2025, 11, 15));
        await fixture.InsertTransactionAsync(
            robertoId, 150m, 2, 1, "Ingreso USD 2", "Cliente",
            new DateOnly(2025, 12, 31));
        fixture.Factory.ConfigureExchangeRateResponse(
            HttpStatusCode.OK,
            ValidHexaRateJson());
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/reports/balance" +
            $"?personId={robertoId}" +
            "&startDate=2025-10-01" +
            "&endDate=2025-12-31" +
            "&currency=2");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetProperty("totalBob").GetDecimal().ShouldBe(6920m);
        data.GetProperty("totalUsd").GetDecimal().ShouldBe(350m);
        data.GetProperty("convertedAmount").GetDecimal().ShouldBe(1000m);
        data.GetProperty("totalBalance").GetDecimal().ShouldBe(1350m);
        data.GetProperty("currency").GetInt16().ShouldBe((short)2);
        data.GetProperty("exchangeRate").GetDecimal().ShouldBe(6.92m);
        fixture.Factory.ExchangeRateRequestCount.ShouldBe(1);
    }

    [Fact(DisplayName = "IT-CU5-03: Report date boundaries are inclusive")]
    public async Task
        IT_CU5_03_GetBalance_BoundaryDates_ReturnsInclusivePeriodTotal()
    {
        // Arrange
        var personId = await fixture.InsertPersonAsync(
            "Carla",
            "Gutiérrez");
        await fixture.InsertTransactionAsync(
            personId, 100m, 1, 1, "Antes", "Cliente",
            new DateOnly(2025, 11, 30));
        await fixture.InsertTransactionAsync(
            personId, 200m, 1, 1, "Límite inicial", "Cliente",
            new DateOnly(2025, 12, 1));
        await fixture.InsertTransactionAsync(
            personId, 300m, 1, 1, "Dentro", "Cliente",
            new DateOnly(2025, 12, 15));
        await fixture.InsertTransactionAsync(
            personId, 400m, 1, 1, "Límite final", "Cliente",
            new DateOnly(2025, 12, 31));
        await fixture.InsertTransactionAsync(
            personId, 500m, 1, 1, "Después", "Cliente",
            new DateOnly(2026, 1, 1));
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/reports/balance" +
            $"?personId={personId}" +
            "&startDate=2025-12-01" +
            "&endDate=2025-12-31" +
            "&currency=1");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetProperty("totalBob").GetDecimal().ShouldBe(900m);
        data.GetProperty("totalUsd").GetDecimal().ShouldBe(0m);
        data.GetProperty("totalBalance").GetDecimal().ShouldBe(900m);
        fixture.Factory.ExchangeRateRequestCount.ShouldBe(0);
    }

    [Fact(DisplayName = "IT-CU5-04: Report includes only active person incomes")]
    public async Task
        IT_CU5_04_GetBalance_MixedTransactions_ReturnsOnlyActivePersonIncome()
    {
        // Arrange
        var personId = await fixture.InsertPersonAsync(
            "Carla",
            "Gutiérrez");
        var otherPersonId = await fixture.InsertPersonAsync(
            "Otra",
            "Persona");
        await fixture.InsertTransactionAsync(
            personId, 1000m, 1, 1, "Ingreso activo 1", "Cliente",
            new DateOnly(2025, 12, 1));
        await fixture.InsertTransactionAsync(
            personId, 500m, 1, 1, "Ingreso activo 2", "Cliente",
            new DateOnly(2025, 12, 2));
        await fixture.InsertTransactionAsync(
            personId, 700m, 1, 2, "Egreso", "Comercio",
            new DateOnly(2025, 12, 3));
        await fixture.InsertTransactionAsync(
            personId, 900m, 1, 1, "Ingreso eliminado", "Cliente",
            new DateOnly(2025, 12, 4),
            deletionMark: 9);
        await fixture.InsertTransactionAsync(
            otherPersonId, 2000m, 1, 1, "Ingreso ajeno", "Cliente",
            new DateOnly(2025, 12, 5));
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/reports/balance" +
            $"?personId={personId}" +
            "&startDate=2025-12-01" +
            "&endDate=2025-12-31" +
            "&currency=1");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetProperty("totalBob").GetDecimal().ShouldBe(1500m);
        data.GetProperty("totalUsd").GetDecimal().ShouldBe(0m);
        data.GetProperty("totalBalance").GetDecimal().ShouldBe(1500m);
        fixture.Factory.ExchangeRateRequestCount.ShouldBe(0);
    }

    private static string ValidHexaRateJson()
    {
        return
            """
            {
              "status_code": 200,
              "data": {
                "base": "USD",
                "target": "BOB",
                "mid": 6.92,
                "unit": 1,
                "timestamp": "2025-12-31T12:00:00Z"
              }
            }
            """;
    }
}
