using System.Diagnostics;
using JY_SGFP.Api.Contracts;
using HttpProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace JY_SGFP.Api.Responses;

public static class ApiResponseFactory
{
    public static ResponseMetadata CreateMetadata(
        HttpContext context)
    {
        return new ResponseMetadata(
            Timestamp: DateTimeOffset.UtcNow,
            TraceId: Activity.Current?.TraceId.ToString(),
            CorrelationId: context.TraceIdentifier
        );
    }

    public static ApiResponse<T> Success<T>(
        HttpContext context,
        T data,
        string code,
        string message,
        int status = StatusCodes.Status200OK)
    {
        return new ApiResponse<T>(
            Success: true,
            Status: status,
            Code: code.ToUpperInvariant(),
            Message: message,
            Data: data,
            Metadata: CreateMetadata(context)
        );
    }

    public static HttpProblemDetails Error(
        HttpContext context,
        int status,
        string title,
        string detail,
        string code)
    {
        var normalizedCode = code.ToUpperInvariant();

        var problemDetails = new HttpProblemDetails
        {
            Type = $"urn:jy-sgfp:errors:{code.ToLowerInvariant().Replace('_', '-')}",
            Title = title,
            Status = status,
            Detail = detail,
            Instance = context.Request.Path.Value ?? "/"
        };

        problemDetails.Extensions["success"] = false;

        problemDetails.Extensions["code"] = normalizedCode;

        problemDetails.Extensions["metadata"] =
            CreateMetadata(context);

        return problemDetails;
    }
}