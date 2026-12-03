using JY_SGFP.Application.Ports;
using JY_SGFP.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace JY_SGFP.Infrastructure.Persistence.Repositories;

public sealed class PersonRepository(
    ApplicationDbContext dbContext)
    : IPersonRepository
{
    public Task<bool> ExistsAsync(
        long personId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Persons
            .AnyAsync(
                x => x.Id == personId &&
                     x.DeletionMark ==
                        ConceptCodes.DeletionMark.Active,
                cancellationToken);
    }
}