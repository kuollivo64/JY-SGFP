namespace JY_SGFP.Api.Contracts;

public sealed record ApiResponse<T>(
    bool Success,
    int Status,
    string Code,
    string Message,
    T Data,
    ResponseMetadata Metadata
);