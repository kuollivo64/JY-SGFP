namespace JY_SGFP.Api.Contracts;

public sealed record ProblemDetails(
    string Type,
    string Title,
    int Status,
    string Detail,
    string Instance,
    bool Success,
    string Code,
    ResponseMetadata Metadata
);