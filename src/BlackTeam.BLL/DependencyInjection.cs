using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Behaviors;
using BlackTeam.BLL.Services;
using BlackTeam.BLL.Services.Game;
using BlackTeam.BLL.Services.Mapping;
using BlackTeam.BLL.Services.Session;
using Microsoft.Extensions.DependencyInjection;

namespace BlackTeam.BLL;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBll(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ITableSessionStore, InMemoryTableSessionStore>();
        services.AddSingleton<IConnectionRegistry, InMemoryConnectionRegistry>();
        services.AddSingleton<GameStateMapper>();

        services.AddScoped<RoundLockService>();
        services.AddScoped<ShoeService>();
        services.AddScoped<SettlementService>();
        services.AddScoped<TableManager>();
        services.AddScoped<TableLifecycleService>();
        services.AddScoped<RoundOrchestrator>();
        services.AddScoped<ITableStateBuilder, TableStateBuilder>();

        services.AddScoped<TableExecutionContext>();
        services.AddScoped<ITableExecutionContext>(sp => sp.GetRequiredService<TableExecutionContext>());

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(ServiceCollectionExtensions).Assembly);
            cfg.AddOpenBehavior(typeof(TableLockBehavior<,>));
            cfg.AddOpenBehavior(typeof(TableRoundTransactionBehavior<,>));
        });

        return services;
    }
}
