using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence.Configurations;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BlackTeam.DAL.Persistence;

internal sealed class BlackjackDbContext : DbContext, IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<GameTable> GameTables => Set<GameTable>();
    public DbSet<TableConfiguration> TableConfigurations => Set<TableConfiguration>();

    public BlackjackDbContext(DbContextOptions<BlackjackDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new PlayerConfiguration());
        modelBuilder.ApplyConfiguration(new GameTableConfiguration());
        modelBuilder.ApplyConfiguration(new TableConfigurationConfiguration());
        base.OnModelCreating(modelBuilder);
    }
}
