using JY_SGFP.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JY_SGFP.Infrastructure.Persistence;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<ExchangeRate> ExchangeRates =>
        Set<ExchangeRate>();

    public DbSet<Person> Persons =>
        Set<Person>();

    public DbSet<Concept> Concepts =>
        Set<Concept>();

    public DbSet<Transaction> Transactions =>
        Set<Transaction>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }
}