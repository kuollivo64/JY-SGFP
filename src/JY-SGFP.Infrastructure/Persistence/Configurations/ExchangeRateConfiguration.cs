using JY_SGFP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JY_SGFP.Infrastructure.Persistence.Configurations;

public sealed class ExchangeRateConfiguration
    : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(
        EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("sgtca", "public");

        builder.HasKey(x => x.Id)
            .HasName("pk_sgtca");

        builder.Property(x => x.Id)
            .HasColumnName("tcaidtipo")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.BaseCurrency)
            .HasColumnName("tcamonori")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.TargetCurrency)
            .HasColumnName("tcamondes")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.Rate)
            .HasColumnName("tcavalcam")
            .HasPrecision(14, 5)
            .IsRequired();

        builder.Property(x => x.Date)
            .HasColumnName("tcafeccam")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.DeletionMark)
            .HasColumnName("tcamarbaj")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("tcafecreg")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("tcafecact")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => new
        {
            x.BaseCurrency,
            x.TargetCurrency,
            x.Date
        })
        .IsUnique()
        .HasDatabaseName("uq_sgtca_mon_fec");
    }
}