using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JY_SGFP.Infrastructure.Persistence.Repositories;

public sealed class ExchangeRateRepository(
    ApplicationDbContext dbContext)
    : IExchangeRateRepository
{
    public async Task<ExchangeRate?> GetByDateAsync(
        short baseCurrency,
        short targetCurrency,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ExchangeRates
            .AsNoTracking()
            .Where(x =>
                x.BaseCurrency == baseCurrency &&
                x.TargetCurrency == targetCurrency &&
                x.Date == date &&
                x.DeletionMark == 0)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(
        ExchangeRate exchangeRate,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO public.sgtca (
                tcamonori,
                tcamondes,
                tcavalcam,
                tcafeccam,
                tcamarbaj,
                tcafecreg
            )
            VALUES (
                {exchangeRate.BaseCurrency},
                {exchangeRate.TargetCurrency},
                {exchangeRate.Rate},
                {exchangeRate.Date},
                {exchangeRate.DeletionMark},
                {exchangeRate.CreatedAt}
            )
            ON CONFLICT (
                tcamonori,
                tcamondes,
                tcafeccam
            )
            DO NOTHING
            """,
            cancellationToken);
    }
}