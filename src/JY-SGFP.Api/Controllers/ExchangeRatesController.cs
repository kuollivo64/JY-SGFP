using JY_SGFP.Api.Contracts;
using JY_SGFP.Api.Responses;
using JY_SGFP.Application.DTOs.ExchangeRates;
using JY_SGFP.Application.Services;
using Microsoft.AspNetCore.Mvc;

using ErrorResponse = JY_SGFP.Api.Contracts.ProblemDetails;

namespace JY_SGFP.Api.Controllers;

[ApiController]
[Route("api/v1/exchange-rates")]
public sealed class ExchangeRatesController(
    ExchangeRateService exchangeRateService)
    : ControllerBase
{
    // Caso de Uso 04
    // Obtención de Información de Cambio de Moneda

    [HttpGet("latest")]
    [ProducesResponseType(typeof(ApiResponse<ExchangeRateDto>), StatusCodes.Status200OK,"application/json")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status502BadGateway,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status504GatewayTimeout, "application/problem+json")]

    public async Task<ActionResult<ApiResponse<ExchangeRateDto>>>
        GetLatest(CancellationToken cancellationToken)
    {
        var result = await exchangeRateService.GetCurrentRateAsync(cancellationToken);

        var response = ApiResponseFactory.Success(
            HttpContext,
            result,
            "EXCHANGE_RATE_RETRIEVED",
            "Tipo de cambio obtenido correctamente."
        );

        return Ok(response);
    }
}