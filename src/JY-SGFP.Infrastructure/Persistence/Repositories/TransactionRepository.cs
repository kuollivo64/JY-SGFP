using JY_SGFP.Application.DTOs.Reports;
using JY_SGFP.Application.DTOs.Transactions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Constants;
using JY_SGFP.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JY_SGFP.Infrastructure.Persistence.Repositories;

public sealed class TransactionRepository(
    ApplicationDbContext dbContext)
    : ITransactionRepository
{
    public async Task<long> SaveAsync(
        Transaction transaction,
        CancellationToken cancellationToken = default)
    {
        dbContext.Transactions.Add(transaction);

        await dbContext.SaveChangesAsync(
            cancellationToken);

        return transaction.Id;
    }

    public async Task<IReadOnlyList<TransactionHistoryDto>>
        GetTransactionsAsync(
            long personId,
            short transactionType,
            CancellationToken cancellationToken = default)
    {
        var transactions = dbContext.Transactions
            .AsNoTracking()
            .Where(x =>
                x.PersonId == personId &&
                x.TransactionType == transactionType &&
                x.DeletionMark ==
                    ConceptCodes.DeletionMark.Active);

        return await BuildQuery(transactions)
            .ToListAsync(cancellationToken);
    }

    public async Task<TransactionHistoryDto?> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var transactions = dbContext.Transactions
            .AsNoTracking()
            .Where(x =>
                x.Id == id &&
                x.DeletionMark ==
                    ConceptCodes.DeletionMark.Active);

        return await BuildQuery(transactions)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CurrencyTotalDto>>
        GetIncomeTotalsAsync(
            long personId,
            DateOnly startDate,
            DateOnly endDate,
            CancellationToken cancellationToken = default)
    {
        var query = dbContext.Transactions
            .AsNoTracking()
            .Where(x =>
                x.PersonId == personId &&
                x.TransactionType ==
                    ConceptCodes.TransactionType.Income &&
                x.DeletionMark ==
                    ConceptCodes.DeletionMark.Active &&
                x.ReceivedDate >= startDate &&
                x.ReceivedDate <= endDate)
            .GroupBy(x => x.Currency)
            .Select(group => new CurrencyTotalDto(
                group.Key,
                group.Sum(x => x.Amount)));

        return await query.ToListAsync(
            cancellationToken);
    }

    private IQueryable<TransactionHistoryDto> BuildQuery(
        IQueryable<Transaction> transactions)
    {
        return
            from transaction in transactions

            join currency in dbContext.Concepts
                .AsNoTracking()
                .Where(x =>
                    x.Prefix == ConceptCodes.Currency.Prefix)

            on transaction.Currency equals currency.Correlative
                into currencies

            from currency in currencies.DefaultIfEmpty()

            join type in dbContext.Concepts
                .AsNoTracking()
                .Where(x =>
                    x.Prefix == ConceptCodes.TransactionType.Prefix)

            on transaction.TransactionType equals type.Correlative
                into types

            from type in types.DefaultIfEmpty()

            orderby transaction.ReceivedDate descending,
                    transaction.Id descending

            select new TransactionHistoryDto(
                transaction.Id,
                transaction.PersonId,
                transaction.Amount,
                transaction.Description,
                transaction.ReceivedDate,
                transaction.Origin,
                transaction.Currency,
                currency == null
                    ? "Moneda no disponible"
                    : currency.Description,
                transaction.TransactionType,
                type == null
                    ? "Tipo no disponible"
                    : type.Description,
                transaction.CreatedAt);
    }
}