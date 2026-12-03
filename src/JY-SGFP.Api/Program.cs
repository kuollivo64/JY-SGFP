using JY_SGFP.Api.Configuration;
using JY_SGFP.Api.ExceptionHandling;
using JY_SGFP.Api.Middlewares;
using JY_SGFP.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using JY_SGFP.Application.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

var port = int.TryParse(
    Environment.GetEnvironmentVariable("PORT"),
    out var configuredPort) &&
    configuredPort is > 0 and <= 65535
        ? configuredPort
        : 8080;

builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Host.AddStructuredLogging();

builder.Services.AddValidatedOptions(
    builder.Configuration);

builder.Services.AddProblemDetails();

builder.Services
    .AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory =
            ValidationProblemDetailsFactory.Create;
    });

builder.Services.AddCors(options =>
{
    var origins = builder.Configuration
        .GetSection(CorsOptions.SectionName)
        .Get<CorsOptions>()?.AllowedOrigins ?? [];

    options.AddPolicy("DefaultCors", policy =>
    {
        if (origins.Length > 0)
        {
            policy
                .WithOrigins(origins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .WithExposedHeaders("X-Correlation-Id");
        }
    });
});

builder.Services.Configure<ForwardedHeadersOptions>(
    options =>
    {
        options.ForwardedHeaders =
            ForwardedHeaders.XForwardedProto;

        options.ForwardLimit = 1;

        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

builder.Services.AddApplicationTelemetry(
    builder.Configuration,
    builder.Environment);

builder.Services.AddApplicationHealthChecks();

builder.Services.AddInfrastructure();

builder.Services.AddApplicationOpenApi();

builder.Services.AddScoped<ExchangeRateService>();
builder.Services.AddScoped<IncomeService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<BalanceReportService>();

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseExceptionHandler();

app.UseMiddleware<RequestLoggingMiddleware>();

app.UseForwardedHeaders();

app.UseApplicationStatusCodes();

app.UseRouting();

app.UseCors("DefaultCors");

app.MapOpenApi("/openapi/{documentName}.json");

// Swagger UI es compatible con .NET 10 y consume
// el documento OpenAPI nativo sin otro generador.
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "swagger";

    options.SwaggerEndpoint(
        "/openapi/v1.json",
        "JY-SGFP API v1");

    options.DocumentTitle = "JY-SGFP API";
});

app.MapControllers();

app.MapApplicationHealthChecks();

app.Run();

public partial class Program
{
}

//app.MapGet("/diagnostics/exception", () =>
//{
//    throw new InvalidOperationException(
//        "Este es un detalle interno que no debe exponerse.");
//});