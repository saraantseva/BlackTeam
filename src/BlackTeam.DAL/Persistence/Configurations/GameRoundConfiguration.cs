using BlackTeam.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlackTeam.DAL.Persistence.Configurations;

public sealed class GameRoundConfiguration : IEntityTypeConfiguration<GameRound>
{
    public void Configure(EntityTypeBuilder<GameRound> builder)
    {
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .UsePropertyAccessMode(PropertyAccessMode.Property);

        builder.HasOne(x => x.Configuration)
            .WithMany()
            .HasForeignKey(x => x.ConfigurationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.OwnsMany(x => x.DealerCards, cb =>
        {
            cb.ToJson();
        });

        builder.HasMany(x => x.Hands)
            .WithOne()
            .HasForeignKey(x => x.RoundId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}