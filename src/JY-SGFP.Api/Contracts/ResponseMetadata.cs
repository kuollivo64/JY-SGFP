namespace JY_SGFP.Api.Contracts;

public sealed record ResponseMetadata(
    DateTimeOffset Timestamp,
    string? TraceId,
    string CorrelationId
);