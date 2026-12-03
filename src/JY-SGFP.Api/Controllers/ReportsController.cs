using System.ComponentModel.DataAnnotations;
using JY_SGFP.Api.Contracts;
using JY_SGFP.Api.Responses;
using JY_SGFP.Application.DTOs.Reports;
using JY_SGFP.Application.Services;
using Microsoft.AspNetCore.Mvc;

using ErrorResponse =
    JY_SGFP.Api.Contracts.ProblemDetails;

namespace JY_SGFP.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
public sealed class ReportsController(
    BalanceReportService balanceReportService)
    : ControllerBase
{
    [HttpGet("balance")]
    [ProducesResponseType(typeof(ApiResponse<BalanceReportDto>),StatusCodes.Status200OK,"application/json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status400BadRequest,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status422UnprocessableEntity,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status503ServiceUnavailable,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status500InternalServerError,"application/problem+json")]
    public async Task<ActionResult<ApiResponse<BalanceReportDto>>>
        GetBalance(
            [FromQuery, Required] long? personId,
            [FromQuery, Required] DateOnly? startDate,
            [FromQuery, Required] DateOnly? endDate,
            [FromQuery, Required] short? currency,
            CancellationToken cancellationToken)
    {
        var result =
            await balanceReportService.GetBalanceAsync(
                personId!.Value,
                startDate!.Value,
                endDate!.Value,
                currency!.Value,
                cancellationToken);

        var response = ApiResponseFactory.Success(
            HttpContext,
            result,
            "BALANCE_REPORT_RETRIEVED",
            "Balance consolidado obtenido correctamente.");

        return Ok(response);
    }
}