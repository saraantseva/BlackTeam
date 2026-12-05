using BlackTeam.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlackTeam.DAL.Persistence.Configurations;

internal sealed class TableConfigurationConfiguration : IEntityTypeConfiguration<TableConfiguration>
{
    public void Configure(EntityTypeBuilder<TableConfiguration> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Variant)
            .HasConversion<string>();

        builder.Property(x => x.MinBet).HasPrecision(18, 2);
        builder.Property(x => x.MaxBet).HasPrecision(18, 2);
        builder.Property(x => x.BlackjackPayout).HasPrecision(5, 2);
        builder.Property(x => x.InsurancePayout).HasPrecision(5, 2);
    }
}