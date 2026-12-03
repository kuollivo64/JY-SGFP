using JY_SGFP.Api.Contracts;
using JY_SGFP.Api.Responses;
using JY_SGFP.Application.DTOs.Incomes;
using JY_SGFP.Application.Services;
using Microsoft.AspNetCore.Mvc;

using ErrorResponse =
    JY_SGFP.Api.Contracts.ProblemDetails;

namespace JY_SGFP.Api.Controllers;

[ApiController]
[Route("api/v1/incomes")]
public sealed class IncomesController(
    IncomeService incomeService)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<IncomeDto>),StatusCodes.Status201Created,"application/json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status400BadRequest,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status422UnprocessableEntity,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status500InternalServerError,"application/problem+json")]

    public async Task<ActionResult<ApiResponse<IncomeDto>>>
        Create(
            [FromBody] CreateIncomeRequest request,
            CancellationToken cancellationToken)
    {
        var result = await incomeService.CreateAsync(
            request,
            cancellationToken);

        var response = ApiResponseFactory.Success(
            HttpContext,
            result,
            "INCOME_CREATED",
            "Ingreso registrado correctamente.",
            StatusCodes.Status201Created);

        return StatusCode(
            StatusCodes.Status201Created,
            response);
    }
}