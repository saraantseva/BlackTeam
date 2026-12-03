using BlackTeam.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace BlackTeam.DAL.Persistence;

public sealed class BlackjackDbContext : DbContext
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<GameTable> GameTables => Set<GameTable>();
    public DbSet<TableConfiguration> TableConfigurations => Set<TableConfiguration>();
    public DbSet<Shoe> Shoes => Set<Shoe>();
    public DbSet<GameRound> GameRounds => Set<GameRound>();
    public DbSet<Hand> Hands => Set<Hand>();
    public DbSet<Bet> Bets => Set<Bet>();

    public BlackjackDbContext(DbContextOptions<BlackjackDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BlackjackDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}