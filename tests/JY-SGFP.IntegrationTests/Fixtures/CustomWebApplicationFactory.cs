using System.Net;
using System.Net.Http.Headers;
using System.Text;
using JY_SGFP.Application.Ports;
using JY_SGFP.Infrastructure.BackgroundServices;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace JY_SGFP.IntegrationTests.Fixtures;

public sealed class CustomWebApplicationFactory(
    string connectionString)
    : WebApplicationFactory<Program>
{
    private Func<
        HttpRequestMessage,
        CancellationToken,
        HttpResponseMessage> _exchangeRateResponder =
            static (_, _) => throw new InvalidOperationException(
                "No se configuró una respuesta HTTP simulada para HexaRate.");

    private int _exchangeRateRequestCount;
    private string? _lastExchangeRateRequestUri;

    public int ExchangeRateRequestCount =>
        Volatile.Read(ref _exchangeRateRequestCount);

    public string? LastExchangeRateRequestUri =>
        Volatile.Read(ref _lastExchangeRateRequestUri);

    public void ConfigureExchangeRateResponse(
        HttpStatusCode statusCode,
        string content,
        bool retryImmediately = false)
    {
        Interlocked.Exchange(
            ref _exchangeRateResponder,
            (request, _) =>
            {
                var response = new HttpResponseMessage(statusCode)
                {
                    RequestMessage = request,
                    Content = new StringContent(
                        content,
                        Encoding.UTF8,
                        "application/json")
                };

                if (retryImmediately)
                {
                    response.Headers.RetryAfter =
                        new RetryConditionHeaderValue(
                            TimeSpan.Zero);
                }

                return response;
            });

        Interlocked.Exchange(ref _exchangeRateRequestCount, 0);
        Volatile.Write(ref _lastExchangeRateRequestUri, null);
    }

    public void ResetExchangeRateHandler()
    {
        Interlocked.Exchange(
            ref _exchangeRateResponder,
            static (_, _) => throw new InvalidOperationException(
                "No se configuró una respuesta HTTP simulada para HexaRate."));
        Interlocked.Exchange(ref _exchangeRateRequestCount, 0);
        Volatile.Write(ref _lastExchangeRateRequestUri, null);
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Default"] =
                            connectionString,
                        ["OpenTelemetry:Exporter"] = "None"
                    });
            });

        builder.ConfigureTestServices(services =>
        {
            var backgroundServiceDescriptors = services
                .Where(descriptor =>
                    descriptor.ServiceType == typeof(IHostedService) &&
                    descriptor.ImplementationType ==
                        typeof(ExchangeRateBackgroundService))
                .ToArray();

            foreach (var descriptor in backgroundServiceDescriptors)
            {
                services.Remove(descriptor);
            }

            services
                .AddHttpClient(nameof(IExchangeRateProvider))
                .ConfigurePrimaryHttpMessageHandler(
                    () => new FakeExchangeRateHttpHandler(
                        DispatchExchangeRateRequest));
        });
    }

    private HttpResponseMessage DispatchExchangeRateRequest(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _exchangeRateRequestCount);
        Volatile.Write(
            ref _lastExchangeRateRequestUri,
            request.RequestUri?.ToString());

        var responder = Volatile.Read(
            ref _exchangeRateResponder);

        return responder(request, cancellationToken);
    }
}
