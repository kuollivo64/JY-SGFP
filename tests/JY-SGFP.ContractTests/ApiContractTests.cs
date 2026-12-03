using System.Net;
using System.Text.Json;
using Shouldly;
using Xunit;

namespace JY_SGFP.ContractTests;

public sealed class ApiContractTests(
    ContractApiFactory factory)
    : IClassFixture<ContractApiFactory>
{
    [Fact]
    public async Task LiveHealth_ShouldReturnOk()
    {
        using var client = factory.CreateClient();

        using var response =
            await client.GetAsync("/health/live");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UnknownRoute_ShouldReturnProblemDetails()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/api/v1/inexistente");

        response.StatusCode.ShouldBe(
            HttpStatusCode.NotFound);

        response.Content.Headers.ContentType?
            .MediaType.ShouldBe("application/problem+json");

        var content =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(content);

        var problem = document.RootElement;

        string[] requiredProperties =
        [
            "type",
            "title",
            "status",
            "detail",
            "instance",
            "traceId",
            "code"
        ];

        foreach (var property in requiredProperties)
        {
            problem.TryGetProperty(property, out _)
                .ShouldBeTrue(
                    $"La propiedad '{property}' es obligatoria.");
        }

        problem.GetProperty("status")
            .GetInt32().ShouldBe(404);

        problem.GetProperty("code")
            .GetString().ShouldBe("RESOURCE_NOT_FOUND");

        problem.GetProperty("instance")
            .GetString().ShouldBe("/api/v1/inexistente");
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/api/v1/inexistente")]
    [InlineData("/swagger")]
    [InlineData("/openapi/v1.json")]
    public async Task Response_ShouldIncludeCorrelationId(
        string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        response.Headers.TryGetValues(
            "X-Correlation-Id",
            out var values).ShouldBeTrue();

        values.ShouldNotBeNull();

        values!.Single().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task RequestCorrelationId_ShouldBePreserved()
    {
        const string expectedCorrelationId =
            "JY-SGFP-CONTRACT-001";

        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/health/live");

        request.Headers.Add(
            "X-Correlation-Id",
            expectedCorrelationId);

        using var response =
            await client.SendAsync(request);

        response.Headers.GetValues("X-Correlation-Id")
            .Single().ShouldBe(expectedCorrelationId);
    }

    [Fact]
    public async Task Swagger_ShouldReturnOk()
    {
        using var client = factory.CreateClient();

        using var response =
            await client.GetAsync("/swagger");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        response.Content.Headers.ContentType
            .ShouldNotBeNull();

        response.Content.Headers.ContentType!
            .MediaType.ShouldBe("text/html");

        var content =
            await response.Content.ReadAsStringAsync();

        content.ShouldContain("JY-SGFP API");

        content.ShouldContain("swagger-ui");
    }

    [Fact]
    public async Task OpenApi_ShouldContainProblemDetailsSchema()
    {
        using var client = factory.CreateClient();

        using var response =
            await client.GetAsync("/openapi/v1.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content =
            await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(content);

        var schemas = document.RootElement
            .GetProperty("components")
            .GetProperty("schemas");

        schemas.TryGetProperty(
            "ProblemDetails",
            out var problemDetails).ShouldBeTrue();

        var properties =
            problemDetails.GetProperty("properties");

        string[] expectedProperties =
        [
            "type",
            "title",
            "status",
            "detail",
            "instance",
            "traceId",
            "code"
        ];

        foreach (var property in expectedProperties)
        {
            properties.TryGetProperty(property, out _)
                .ShouldBeTrue();
        }
    }
}