using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JY_SGFP.IntegrationTests.Fixtures;
using Shouldly;

namespace JY_SGFP.IntegrationTests.Controllers;

[Collection(PostgreSqlCollection.Name)]
public sealed class IncomesTests(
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

    [Fact(DisplayName = "IT-CU1-01: Valid BOB salary is persisted")]
    public async Task
        IT_CU1_01_CreateIncome_ValidBobSalary_PersistsTransaction()
    {
        // Arrange
        var juanId = await fixture.InsertPersonAsync(
            "Juan",
            "Pérez");
        using var client = fixture.Factory.CreateClient();
        var request = new
        {
            personId = juanId,
            amount = 5000m,
            description = "Sueldo",
            receivedDate = "2025-12-01",
            origin = "Empleador",
            currency = 1
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/v1/incomes",
            request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");
        var transactionId = data.GetProperty("id").GetInt64();

        transactionId.ShouldBeGreaterThan(0);
        data.GetProperty("personId").GetInt64().ShouldBe(juanId);
        data.GetProperty("amount").GetDecimal().ShouldBe(5000m);
        data.GetProperty("currency").GetInt16().ShouldBe((short)1);

        await using var connection =
            await fixture.OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                trncodcli,
                trnmonval,
                trnfecing,
                trnmoneda,
                trntiptra,
                trnmarbaj
            FROM public.sgtrn
            WHERE trnidtran = @id;
            """;
        command.Parameters.AddWithValue("id", transactionId);
        await using var reader = await command.ExecuteReaderAsync();

        (await reader.ReadAsync()).ShouldBeTrue();
        reader.GetInt64(0).ShouldBe(juanId);
        reader.GetDecimal(1).ShouldBe(5000m);
        reader.GetFieldValue<DateOnly>(2)
            .ShouldBe(new DateOnly(2025, 12, 1));
        reader.GetInt16(3).ShouldBe((short)1);
        reader.GetInt16(4).ShouldBe((short)1);
        reader.GetInt16(5).ShouldBe((short)0);
    }

    [Fact(DisplayName = "IT-CU1-02: Valid USD income persists USD currency")]
    public async Task
        IT_CU1_02_CreateIncome_ValidUsdIncome_PersistsUsdCurrency()
    {
        // Arrange
        var personId = await fixture.InsertPersonAsync(
            "Juan",
            "Pérez");
        using var client = fixture.Factory.CreateClient();
        var request = new
        {
            personId,
            amount = 250.75m,
            description = "Trabajo freelance",
            receivedDate = "2025-12-02",
            origin = "Cliente exterior",
            currency = 2
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/v1/incomes",
            request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var transactionId = document.RootElement
            .GetProperty("data")
            .GetProperty("id")
            .GetInt64();

        var storedCurrency = await fixture.ScalarAsync<short>(
            """
            SELECT trnmoneda
            FROM public.sgtrn
            WHERE trnidtran = @id;
            """,
            parameters =>
                parameters.AddWithValue("id", transactionId));

        storedCurrency.ShouldBe((short)2);
    }

    [Fact(DisplayName = "IT-CU1-03: Unsupported euro is not persisted")]
    public async Task
        IT_CU1_03_CreateIncome_UnsupportedEuro_ReturnsUnprocessableEntity()
    {
        // Arrange
        var mariaId = await fixture.InsertPersonAsync(
            "María",
            "Flores");
        using var client = fixture.Factory.CreateClient();
        var request = new
        {
            personId = mariaId,
            amount = 800m,
            description = "Consultoría",
            receivedDate = "2025-12-03",
            origin = "Cliente europeo",
            currency = 3
        };

        // Act
        using var response = await client.PostAsJsonAsync(
            "/api/v1/incomes",
            request);

        // Assert
        response.StatusCode.ShouldBe(
            HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType?.MediaType
            .ShouldBe("application/problem+json");
        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("code")
            .GetString().ShouldBe("CURRENCY_NOT_SUPPORTED");

        var count = await fixture.ScalarAsync<long>(
            "SELECT COUNT(*) FROM public.sgtrn;");
        count.ShouldBe(0);
    }

    [Fact(DisplayName = "IT-CU1-04: Two valid incomes get distinct identifiers")]
    public async Task
        IT_CU1_04_CreateIncome_TwoValidRequests_PersistsDistinctTransactions()
    {
        // Arrange
        var personId = await fixture.InsertPersonAsync(
            "Juan",
            "Pérez");
        using var client = fixture.Factory.CreateClient();
        var firstRequest = new
        {
            personId,
            amount = 1000m,
            description = "Primer ingreso",
            receivedDate = "2025-12-01",
            origin = "Cliente A",
            currency = 1
        };
        var secondRequest = new
        {
            personId,
            amount = 200m,
            description = "Segundo ingreso",
            receivedDate = "2025-12-02",
            origin = "Cliente B",
            currency = 2
        };

        // Act
        using var firstResponse = await client.PostAsJsonAsync(
            "/api/v1/incomes",
            firstRequest);
        using var secondResponse = await client.PostAsJsonAsync(
            "/api/v1/incomes",
            secondRequest);

        // Assert
        firstResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        secondResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var firstDocument = JsonDocument.Parse(
            await firstResponse.Content.ReadAsStringAsync());
        using var secondDocument = JsonDocument.Parse(
            await secondResponse.Content.ReadAsStringAsync());
        var firstId = firstDocument.RootElement
            .GetProperty("data").GetProperty("id").GetInt64();
        var secondId = secondDocument.RootElement
            .GetProperty("data").GetProperty("id").GetInt64();

        firstId.ShouldNotBe(secondId);
        var count = await fixture.ScalarAsync<long>(
            "SELECT COUNT(*) FROM public.sgtrn;");
        count.ShouldBe(2);
    }
}
