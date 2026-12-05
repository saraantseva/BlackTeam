using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlackTeam.BLL;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBll(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IConnectionRegistry, InMemoryConnectionRegistry>();
        services.AddSingleton<ITableSessionStore, InMemoryTableSessionStore>();

        services.AddScoped<RoundLockService>();
        services.AddScoped<ShoeService>();
        services.AddScoped<SettlementService>();
        services.AddScoped<GameStateMapper>();
        services.AddScoped<TableManager>();
        services.AddScoped<RoundOrchestrator>();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(ServiceCollectionExtensions).Assembly));
        return services;
    }
}
