using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Abstractions.Services;
using BlackTeam.DAL.Persistence;
using BlackTeam.DAL.Repositories;
using BlackTeam.DAL.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BlackTeam.DAL;

public static class DependencyInjection
{
    public static IServiceCollection AddDal(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<BlackjackDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IGameTableRepository, GameTableRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton<IDistributedLockService, InMemoryLockService>();
        services.AddSingleton<IRandomProvider, RandomProvider>();

        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BlackjackDbContext>();
        await db.Database.MigrateAsync(ct);
    }

    public static IDataProtectionBuilder PersistKeysToBlackjackDatabase(
        this IDataProtectionBuilder builder)
        => builder.PersistKeysToDbContext<BlackjackDbContext>();
}