using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.DAL.Abstractions.Services;
using BlackTeam.DAL.Persistence;
using BlackTeam.DAL.Repositories;
using BlackTeam.DAL.Services;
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
        services.AddScoped<IShoeRepository, ShoeRepository>();
        services.AddScoped<IGameRoundRepository, GameRoundRepository>();
        services.AddScoped<IHandRepository, HandRepository>();
        services.AddScoped<IBetRepository, BetRepository>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddMemoryCache();
        services.AddSingleton<ICacheService, MemoryCacheService>();
        services.AddSingleton<IDistributedLockService, InMemoryLockService>();
        services.AddSingleton<IRandomProvider, RandomProvider>();

        return services;
    }
}