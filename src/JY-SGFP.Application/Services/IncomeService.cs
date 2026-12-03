using JY_SGFP.Application.DTOs.Incomes;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Constants;
using JY_SGFP.Domain.Entities;

using AppException =
    JY_SGFP.Application.Exceptions.ApplicationException;

namespace JY_SGFP.Application.Services;

public sealed class IncomeService(
    IPersonRepository personRepository,
    IConceptRepository conceptRepository,
    ITransactionRepository transactionRepository)
{
    public async Task<IncomeDto> CreateAsync(
        CreateIncomeRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Verificar que la persona exista
        var personExists = await personRepository.ExistsAsync(
            request.PersonId,
            cancellationToken);

        if (!personExists)
        {
            throw new AppException(
                "PERSON_NOT_FOUND",
                "La persona no existe o no se encuentra activa.",
                ApplicationExceptionCategory.NotFound);
        }

        // 2. Verificar que la moneda sea soportada
        if (request.Currency is not
            (ConceptCodes.Currency.Bob or ConceptCodes.Currency.Usd))
        {
            throw new AppException(
                "CURRENCY_NOT_SUPPORTED",
                "Solo se permiten Bolivianos y Dólares.",
                ApplicationExceptionCategory.BusinessRule);
        }

        var currency = request.Currency.Value;

        // 3. Verificar que la moneda exista en conceptos
        var currencyExists = await conceptRepository.ExistsAsync(
            ConceptCodes.Currency.Prefix,
            currency,
            cancellationToken);

        if (!currencyExists)
        {
            throw new AppException(
                "CURRENCY_NOT_AVAILABLE",
                "La moneda no se encuentra disponible.",
                ApplicationExceptionCategory.BusinessRule);
        }

        // 4. Validar el monto
        if (request.Amount <= 0 ||
            request.Amount > 999999999.99999m ||
            decimal.Round(request.Amount, 5) != request.Amount)
        {
            throw new AppException(
                "INVALID_AMOUNT",
                "El monto debe ser positivo y tener como máximo cinco decimales.",
                ApplicationExceptionCategory.Validation);
        }

        // 5. Validar la fecha
        if (!request.ReceivedDate.HasValue ||
            request.ReceivedDate.Value == default)
        {
            throw new AppException(
                "INVALID_RECEIVED_DATE",
                "La fecha del ingreso no es válida.",
                ApplicationExceptionCategory.Validation);
        }

        // 6. Construir la transacción
        var transaction = new Transaction(
            request.PersonId,
            request.Amount,
            currency,
            ConceptCodes.TransactionType.Income,
            request.Description.Trim(),
            request.Origin.Trim(),
            request.ReceivedDate.Value);

        // 7. Registrar el ingreso
        var id = await transactionRepository.SaveAsync(
            transaction,
            cancellationToken);

        // 8. Retornar el resultado
        return new IncomeDto(
            id,
            transaction.PersonId,
            transaction.Amount,
            transaction.Description,
            transaction.ReceivedDate,
            transaction.Origin,
            transaction.Currency);
    }
}