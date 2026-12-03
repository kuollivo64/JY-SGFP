using JY_SGFP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JY_SGFP.Infrastructure.Persistence.Configurations;

public sealed class TransactionConfiguration
    : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("sgtrn", "public");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("trnidtran")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.PersonId)
            .HasColumnName("trncodcli");

        builder.Property(x => x.Amount)
            .HasColumnName("trnmonval")
            .HasPrecision(14, 5);

        builder.Property(x => x.Currency)
            .HasColumnName("trnmoneda")
            .HasColumnType("smallint");

        builder.Property(x => x.TransactionType)
            .HasColumnName("trntiptra")
            .HasColumnType("smallint");

        builder.Property(x => x.Description)
            .HasColumnName("trndescri")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Origin)
            .HasColumnName("trnorigen")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.DeletionMark)
            .HasColumnName("trnmarbaj")
            .HasColumnType("smallint");

        builder.Property(x => x.ReceivedDate)
            .HasColumnName("trnfecing")
            .HasColumnType("date");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("trnfecreg")
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("trnfecact")
            .HasColumnType("timestamp with time zone");
    }
}