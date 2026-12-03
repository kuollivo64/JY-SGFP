using JY_SGFP.Application.DTOs.Transactions;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Constants;

using AppException =
    JY_SGFP.Application.Exceptions.ApplicationException;

namespace JY_SGFP.Application.Services;

public sealed class TransactionService(
    IPersonRepository personRepository,
    IConceptRepository conceptRepository,
    ITransactionRepository transactionRepository)
{
    public async Task<IReadOnlyList<TransactionHistoryDto>>
        GetHistoryAsync(
            long personId,
            short transactionType,
            CancellationToken cancellationToken = default)
    {
        // 1. Validar código de persona
        if (personId <= 0)
        {
            throw new AppException(
                "INVALID_PERSON_ID",
                "El código de persona no es válido.",
                ApplicationExceptionCategory.Validation);
        }

        // 2. Verificar existencia de la persona
        var personExists =
            await personRepository.ExistsAsync(
                personId,
                cancellationToken);

        if (!personExists)
        {
            throw new AppException(
                "PERSON_NOT_FOUND",
                "La persona no existe o no se encuentra activa.",
                ApplicationExceptionCategory.NotFound);
        }

        // 3. Validar tipo de transacción soportado
        if (transactionType is not
            (ConceptCodes.TransactionType.Income or
             ConceptCodes.TransactionType.Expense))
        {
            throw new AppException(
                "TRANSACTION_TYPE_NOT_SUPPORTED",
                "El tipo de transacción no está soportado.",
                ApplicationExceptionCategory.BusinessRule);
        }

        // 4. Verificar tipo de transacción en conceptos
        var typeExists =
            await conceptRepository.ExistsAsync(
                ConceptCodes.TransactionType.Prefix,
                transactionType,
                cancellationToken);

        if (!typeExists)
        {
            throw new AppException(
                "TRANSACTION_TYPE_NOT_AVAILABLE",
                "El tipo de transacción no se encuentra disponible.",
                ApplicationExceptionCategory.BusinessRule);
        }

        // 5. Recuperar historial
        return await transactionRepository.GetTransactionsAsync(
            personId,
            transactionType,
            cancellationToken);
    }
    public async Task<TransactionHistoryDto> GetByIdAsync(
    long id,
    CancellationToken cancellationToken = default)
    {
        // 1. Validar identificador
        if (id <= 0)
        {
            throw new AppException(
                "INVALID_TRANSACTION_ID",
                "El identificador de la transacción no es válido.",
                ApplicationExceptionCategory.Validation);
        }

        // 2. Consultar transacción
        var transaction =
            await transactionRepository.GetByIdAsync(
                id,
                cancellationToken);

        // 3. Verificar existencia
        if (transaction is null)
        {
            throw new AppException(
                "TRANSACTION_NOT_FOUND",
                "No se encontró la transacción solicitada.",
                ApplicationExceptionCategory.NotFound);
        }

        // 4. Retornar información
        return transaction;
    }
}