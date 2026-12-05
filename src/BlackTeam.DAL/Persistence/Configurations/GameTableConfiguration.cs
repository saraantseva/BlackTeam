using BlackTeam.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlackTeam.DAL.Persistence.Configurations;

internal sealed class GameTableConfiguration : IEntityTypeConfiguration<GameTable>
{
    public void Configure(EntityTypeBuilder<GameTable> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasOne(x => x.Configuration)
            .WithMany()
            .HasForeignKey(x => x.ConfigurationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}