using JY_SGFP.Api.Contracts;
using JY_SGFP.Api.Responses;
using JY_SGFP.Application.DTOs.Transactions;
using JY_SGFP.Application.Services;
using JY_SGFP.Domain.Constants;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using ErrorResponse =
    JY_SGFP.Api.Contracts.ProblemDetails;

namespace JY_SGFP.Api.Controllers;

[ApiController]
[Route("api/v1/transactions")]
public sealed class TransactionsController(
    TransactionService transactionService)
    : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<TransactionHistoryDto>>),StatusCodes.Status200OK,"application/json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status400BadRequest,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status422UnprocessableEntity,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status500InternalServerError,"application/problem+json")]
    public async Task<
        ActionResult<ApiResponse<IReadOnlyList<TransactionHistoryDto>>>>
        GetHistory(
            [FromQuery, Required] long? personId,
            CancellationToken cancellationToken,
            [FromQuery] short transactionType = ConceptCodes.TransactionType.Income
        )
    {
        var result = await transactionService.GetHistoryAsync(
            personId!.Value,
            transactionType,
            cancellationToken);

        var response = ApiResponseFactory.Success(
            HttpContext,
            result,
            "TRANSACTION_HISTORY_RETRIEVED",
            "Historial de transacciones obtenido correctamente.");

        return Ok(response);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<TransactionHistoryDto>),StatusCodes.Status200OK,"application/json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status400BadRequest,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status404NotFound,"application/problem+json")]
    [ProducesResponseType(typeof(ErrorResponse),StatusCodes.Status500InternalServerError,"application/problem+json")]
    public async Task<ActionResult<ApiResponse<TransactionHistoryDto>>>
    GetById(
        [FromRoute] long id,
        CancellationToken cancellationToken)
    {
        var result = await transactionService.GetByIdAsync(
            id,
            cancellationToken);

        var response = ApiResponseFactory.Success(
            HttpContext,
            result,
            "TRANSACTION_RETRIEVED",
            "Transacción obtenida correctamente.");

        return Ok(response);
    }
}