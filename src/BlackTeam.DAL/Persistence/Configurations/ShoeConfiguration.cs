using BlackTeam.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlackTeam.DAL.Persistence.Configurations;

public sealed class ShoeConfiguration : IEntityTypeConfiguration<Shoe>
{
    public void Configure(EntityTypeBuilder<Shoe> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne<GameTable>()
            .WithMany()
            .HasForeignKey(x => x.TableId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.OwnsMany(x => x.Cards, cb =>
        {
            cb.ToJson();
        });

        builder.Navigation(x => x.Cards)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(x => x.TotalCards);
        builder.Ignore(x => x.CardsRemaining);
    }
}