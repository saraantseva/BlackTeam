using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Behaviors;
using BlackTeam.BLL.Options;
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
        services.AddOptions<TableTimeoutOptions>()
            .Validate(
                o => o.DisconnectGracePeriod > TimeSpan.Zero
                     && o.BettingTimeout > TimeSpan.Zero
                     && o.PlayerTurnTimeout > TimeSpan.Zero,
                "All table timeouts must be positive.")
            .ValidateOnStart();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ITableSessionStore, InMemoryTableSessionStore>();
        services.AddSingleton<GameStateMapper>();

        services.AddScoped<RoundLockService>();
        services.AddScoped<ILobbyBuilder, LobbyBuilder>();
        services.AddScoped<ITableBroadcaster, TableBroadcaster>();
        services.AddScoped<ITableTransactionExecutor, TableTransactionExecutor>();
        services.AddScoped<ITableRoundRunner, TableRoundRunner>();
        services.AddScoped<ShoeService>();
        services.AddScoped<PlayerWalletService>();
        services.AddScoped<SettlementService>();
        services.AddScoped<TableManager>();
        services.AddScoped<TablePresenceService>();
        services.AddScoped<TableTimeoutService>();
        services.AddScoped<RoundOrchestrator>();
        services.AddScoped<ITableStateBuilder, TableStateBuilder>();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(ServiceCollectionExtensions).Assembly);
            cfg.AddOpenBehavior(typeof(TableLockBehavior<,>));
        });

        return services;
    }
}