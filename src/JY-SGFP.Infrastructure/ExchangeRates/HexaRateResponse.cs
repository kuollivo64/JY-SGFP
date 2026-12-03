using System.Text.Json.Serialization;

namespace JY_SGFP.Infrastructure.ExchangeRates;

internal sealed class HexaRateResponse
{
    [JsonPropertyName("status_code")]
    public int StatusCode { get; init; }

    [JsonPropertyName("data")]
    public HexaRateData? Data { get; init; }
}

internal sealed class HexaRateData
{
    [JsonPropertyName("base")]
    public string Base { get; init; } = string.Empty;

    [JsonPropertyName("target")]
    public string Target { get; init; } = string.Empty;

    [JsonPropertyName("mid")]
    public decimal Mid { get; init; }

    [JsonPropertyName("unit")]
    public int Unit { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; }
}