namespace JY_SGFP.IntegrationTests.Fixtures;

public sealed class FakeExchangeRateHttpHandler(
    Func<
        HttpRequestMessage,
        CancellationToken,
        HttpResponseMessage> responder)
    : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(
            responder(request, cancellationToken));
    }
}
