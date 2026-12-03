using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace JY_SGFP.Infrastructure.Persistence.Repositories;

public sealed class ConceptRepository(
    ApplicationDbContext dbContext)
    : IConceptRepository
{
    public Task<bool> ExistsAsync(
        short prefix,
        short correlative,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Concepts
            .AnyAsync(
                x => x.Prefix == prefix &&
                     x.Correlative == correlative &&
                     x.DeletionMark ==
                        ConceptCodes.DeletionMark.Active,
                cancellationToken);
    }
}