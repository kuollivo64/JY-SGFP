using JY_SGFP.Application.DTOs.Reports;
using JY_SGFP.Application.DTOs.Transactions;
using JY_SGFP.Domain.Entities;

namespace JY_SGFP.Application.Ports;

public interface ITransactionRepository
{
    Task<long> SaveAsync(
        Transaction transaction,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TransactionHistoryDto>>
        GetTransactionsAsync(
            long personId,
            short transactionType,
            CancellationToken cancellationToken = default);

    Task<TransactionHistoryDto?> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CurrencyTotalDto>>
        GetIncomeTotalsAsync(
            long personId,
            DateOnly startDate,
            DateOnly endDate,
            CancellationToken cancellationToken = default);
}