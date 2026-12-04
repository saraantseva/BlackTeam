using BlackTeam.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlackTeam.DAL.Persistence.Configurations;

public sealed class HandConfiguration : IEntityTypeConfiguration<Hand>
{
    public void Configure(EntityTypeBuilder<Hand> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Status).HasConversion<string>();

        builder.OwnsMany(x => x.Cards, cb =>
        {
            cb.ToJson();
        });

        builder.HasMany(x => x.Bets)
            .WithOne()
            .HasForeignKey(x => x.HandId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}