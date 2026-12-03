using JY_SGFP.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JY_SGFP.Infrastructure.Persistence.Configurations;

public sealed class PersonConfiguration
    : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("sgper", "public");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("percodcli")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.FirstName)
            .HasColumnName("pernombre")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.FirstLastName)
            .HasColumnName("perapeuno")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.SecondLastName)
            .HasColumnName("perapedos")
            .HasMaxLength(50);

        builder.Property(x => x.MarriedLastName)
            .HasColumnName("perapecas")
            .HasMaxLength(50);

        builder.Property(x => x.BirthDate)
            .HasColumnName("perfecnac")
            .HasColumnType("date");

        builder.Property(x => x.Address)
            .HasColumnName("perdircli")
            .HasMaxLength(500);

        builder.Property(x => x.Gender)
            .HasColumnName("pergenero")
            .HasColumnType("smallint");

        builder.Property(x => x.DeletionMark)
            .HasColumnName("permarbaj")
            .HasColumnType("smallint");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("perfecreg")
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("perfecact")
            .HasColumnType("timestamp with time zone");
    }
}