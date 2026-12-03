using JY_SGFP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JY_SGFP.Infrastructure.Persistence.Configurations;

public sealed class ConceptConfiguration
    : IEntityTypeConfiguration<Concept>
{
    public void Configure(EntityTypeBuilder<Concept> builder)
    {
        builder.ToTable("sgcon", "public");

        builder.HasKey(x => new
        {
            x.Prefix,
            x.Correlative
        });

        builder.Property(x => x.Prefix)
            .HasColumnName("conprefij")
            .HasColumnType("smallint");

        builder.Property(x => x.Correlative)
            .HasColumnName("concorrel")
            .HasColumnType("smallint");

        builder.Property(x => x.NumericValue)
            .HasColumnName("convalnum")
            .HasColumnType("smallint");

        builder.Property(x => x.Description)
            .HasColumnName("condescri")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.DeletionMark)
            .HasColumnName("conmarbaj")
            .HasColumnType("smallint");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("confecreg")
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("confecact")
            .HasColumnType("timestamp with time zone");
    }
}