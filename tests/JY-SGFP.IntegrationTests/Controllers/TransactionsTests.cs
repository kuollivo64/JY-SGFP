using System.Net;
using System.Text.Json;
using JY_SGFP.IntegrationTests.Fixtures;
using Shouldly;

namespace JY_SGFP.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public sealed class TransactionsTests(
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

    [Fact(DisplayName = "IT-CU2-01: Ana receives exactly fifteen incomes")]
    public async Task
        IT_CU2_01_GetHistory_FifteenIncomes_ReturnsAll()
    {
        // Arrange
        var anaId = await fixture.InsertPersonAsync("Ana", "Rojas");

        for (var day = 1; day <= 15; day++)
        {
            await fixture.InsertTransactionAsync(
                anaId,
                100m * day,
                1,
                1,
                $"Ingreso {day}",
                "Actividad independiente",
                new DateOnly(2025, 11, day));
        }

        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/api/v1/transactions?personId={anaId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetArrayLength().ShouldBe(15);
        data.EnumerateArray().ShouldAllBe(item =>
            item.GetProperty("personId").GetInt64() == anaId);
        data.EnumerateArray().ShouldAllBe(item =>
            item.GetProperty("transactionType").GetInt16() == 1);
    }

    [Fact(DisplayName = "IT-CU2-02: Other persons incomes are excluded")]
    public async Task
        IT_CU2_02_GetHistory_WithOtherPersonsIncomes_ReturnsRequestedPersonOnly()
    {
        // Arrange
        var requestedPersonId = await fixture.InsertPersonAsync(
            "Ana",
            "Rojas");
        var otherPersonId = await fixture.InsertPersonAsync(
            "Otra",
            "Persona");

        await fixture.InsertTransactionAsync(
            requestedPersonId,
            500m,
            1,
            1,
            "Ingreso propio 1",
            "Cliente",
            new DateOnly(2025, 12, 1));
        await fixture.InsertTransactionAsync(
            requestedPersonId,
            700m,
            1,
            1,
            "Ingreso propio 2",
            "Cliente",
            new DateOnly(2025, 12, 2));
        await fixture.InsertTransactionAsync(
            otherPersonId,
            900m,
            1,
            1,
            "Ingreso ajeno",
            "Cliente",
            new DateOnly(2025, 12, 3));

        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/api/v1/transactions?personId={requestedPersonId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetArrayLength().ShouldBe(2);
        data.EnumerateArray().ShouldAllBe(item =>
            item.GetProperty("personId").GetInt64() ==
                requestedPersonId);
    }

    [Fact(DisplayName = "IT-CU2-03: Default history returns only active incomes")]
    public async Task
        IT_CU2_03_GetHistory_MixedTransactions_ReturnsOnlyActiveIncomes()
    {
        // Arrange
        var personId = await fixture.InsertPersonAsync(
            "Ana",
            "Rojas");
        var activeIncomeId = await fixture.InsertTransactionAsync(
            personId,
            1000m,
            1,
            1,
            "Ingreso activo",
            "Cliente",
            new DateOnly(2025, 12, 1));
        await fixture.InsertTransactionAsync(
            personId,
            2000m,
            1,
            1,
            "Ingreso eliminado",
            "Cliente",
            new DateOnly(2025, 12, 2),
            deletionMark: 9);
        await fixture.InsertTransactionAsync(
            personId,
            300m,
            1,
            2,
            "Egreso activo",
            "Comercio",
            new DateOnly(2025, 12, 3));

        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/api/v1/transactions?personId={personId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetArrayLength().ShouldBe(1);
        data[0].GetProperty("id").GetInt64()
            .ShouldBe(activeIncomeId);
        data[0].GetProperty("transactionType").GetInt16()
            .ShouldBe((short)1);
    }

    [Fact(DisplayName = "IT-CU2-04: History is ordered by date and identifier")]
    public async Task
        IT_CU2_04_GetHistory_DifferentAndEqualDates_OrdersDescending()
    {
        // Arrange
        var personId = await fixture.InsertPersonAsync(
            "Ana",
            "Rojas");
        var oldestId = await fixture.InsertTransactionAsync(
            personId,
            100m,
            1,
            1,
            "Antiguo",
            "Cliente",
            new DateOnly(2025, 12, 1));
        var sameDateFirstId = await fixture.InsertTransactionAsync(
            personId,
            200m,
            1,
            1,
            "Misma fecha primero",
            "Cliente",
            new DateOnly(2025, 12, 3));
        var middleId = await fixture.InsertTransactionAsync(
            personId,
            300m,
            1,
            1,
            "Intermedio",
            "Cliente",
            new DateOnly(2025, 12, 2));
        var sameDateLastId = await fixture.InsertTransactionAsync(
            personId,
            400m,
            1,
            1,
            "Misma fecha último",
            "Cliente",
            new DateOnly(2025, 12, 3));

        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/api/v1/transactions?personId={personId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var ids = document.RootElement.GetProperty("data")
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetInt64())
            .ToArray();

        ids.ShouldBe(
        [
            sameDateLastId,
            sameDateFirstId,
            middleId,
            oldestId
        ]);
    }

    [Fact(DisplayName = "IT-CU3-01: Income 42 is returned")]
    public async Task
        IT_CU3_01_GetById_Income42_ReturnsRequestedTransaction()
    {
        // Arrange
        var pedroId = await fixture.InsertPersonAsync(
            "Pedro",
            "Mendoza");
        await fixture.InsertTransactionAsync(
            pedroId,
            5000m,
            1,
            1,
            "Sueldo",
            "Empleador",
            new DateOnly(2025, 12, 1),
            forcedId: 42);
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/transactions/42");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("data")
            .GetProperty("id").GetInt64().ShouldBe(42);
    }

    [Fact(DisplayName = "IT-CU3-02: Missing income 999 returns not found")]
    public async Task
        IT_CU3_02_GetById_MissingIncome999_ReturnsNotFound()
    {
        // Arrange
        await fixture.InsertPersonAsync("Luis", "Vargas");
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/api/v1/transactions/999");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("code")
            .GetString().ShouldBe("TRANSACTION_NOT_FOUND");
    }

    [Fact(DisplayName = "IT-CU3-03: Deleted income returns not found")]
    public async Task
        IT_CU3_03_GetById_DeletedIncome_ReturnsNotFound()
    {
        // Arrange
        var personId = await fixture.InsertPersonAsync(
            "Pedro",
            "Mendoza");
        var transactionId = await fixture.InsertTransactionAsync(
            personId,
            500m,
            1,
            1,
            "Ingreso eliminado",
            "Cliente",
            new DateOnly(2025, 12, 1),
            deletionMark: 9);
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/api/v1/transactions/{transactionId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("code")
            .GetString().ShouldBe("TRANSACTION_NOT_FOUND");
    }

    [Fact(DisplayName = "IT-CU3-04: Income detail matches PostgreSQL")]
    public async Task
        IT_CU3_04_GetById_ExistingIncome_ReturnsCompleteDatabaseDetails()
    {
        // Arrange
        var personId = await fixture.InsertPersonAsync(
            "Pedro",
            "Mendoza");
        var receivedDate = new DateOnly(2025, 12, 5);
        var createdAt = new DateTimeOffset(
            2025,
            12,
            5,
            14,
            30,
            0,
            TimeSpan.Zero);
        var transactionId = await fixture.InsertTransactionAsync(
            personId,
            1234.56m,
            2,
            1,
            "Consultoría especializada",
            "Cliente exterior",
            receivedDate,
            createdAt: createdAt);
        using var client = fixture.Factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/api/v1/transactions/{transactionId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");

        data.GetProperty("id").GetInt64().ShouldBe(transactionId);
        data.GetProperty("personId").GetInt64().ShouldBe(personId);
        data.GetProperty("amount").GetDecimal().ShouldBe(1234.56m);
        data.GetProperty("description").GetString()
            .ShouldBe("Consultoría especializada");
        data.GetProperty("origin").GetString()
            .ShouldBe("Cliente exterior");
        data.GetProperty("currency").GetInt16().ShouldBe((short)2);
        data.GetProperty("currencyDescription").GetString()
            .ShouldBe("USD");
        data.GetProperty("receivedDate").GetDateTime()
            .Date.ShouldBe(receivedDate.ToDateTime(TimeOnly.MinValue));
        data.GetProperty("createdAt").GetDateTimeOffset()
            .ShouldBe(createdAt);
    }
}
