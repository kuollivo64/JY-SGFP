using JY_SGFP.Api.Responses;
using Microsoft.AspNetCore.Mvc;

namespace JY_SGFP.Api.ExceptionHandling;

public static class ValidationProblemDetailsFactory
{
    public static IActionResult Create(
        ActionContext context)
    {
        var errors = context.ModelState
            .Where(item =>
                item.Value is not null &&
                item.Value.Errors.Count > 0)
            .ToDictionary(
                item => item.Key,
                item => item.Value!.Errors
                    .Select(error =>
                        string.IsNullOrWhiteSpace(
                            error.ErrorMessage)
                            ? "El valor proporcionado no es válido."
                            : error.ErrorMessage)
                    .ToArray()
            );

        var problemDetails = ApiResponseFactory.Error(
            context.HttpContext,
            StatusCodes.Status400BadRequest,
            "Error de validación",
            "Uno o más campos contienen valores inválidos.",
            "VALIDATION_ERROR"
        );

        problemDetails.Extensions["errors"] = errors;

        return new ObjectResult(problemDetails)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { "application/problem+json" }
        };
    }
}