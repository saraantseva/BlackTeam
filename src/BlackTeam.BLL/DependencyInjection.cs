using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Commands.CancelRound;
using BlackTeam.BLL.Commands.CloseBetting;
using BlackTeam.BLL.Commands.Double;
using BlackTeam.BLL.Commands.Hit;
using BlackTeam.BLL.Commands.JoinTable;
using BlackTeam.BLL.Commands.LeaveTable;
using BlackTeam.BLL.Commands.PlaceBet;
using BlackTeam.BLL.Commands.Split;
using BlackTeam.BLL.Commands.Stand;
using BlackTeam.BLL.Commands.StartRound;
using BlackTeam.BLL.Commands.Surrender;
using BlackTeam.BLL.Queries.GetBalance;
using BlackTeam.BLL.Queries.GetLobby;
using BlackTeam.BLL.Queries.GetPlayers;
using BlackTeam.BLL.Queries.GetRoundHistory;
using BlackTeam.BLL.Queries.GetTableState;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using Microsoft.Extensions.DependencyInjection;

namespace BlackTeam.BLL;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddBll(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IConnectionRegistry, InMemoryConnectionRegistry>();

        services.AddScoped<RoundLockService>();
        services.AddScoped<ShoeService>();
        services.AddScoped<SettlementService>();
        services.AddScoped<GameStateMapper>();
        services.AddScoped<TableManager>();
        services.AddScoped<RoundOrchestrator>();

        services.AddScoped<ICommandHandler<JoinTableCommand>, JoinTableCommandHandler>();
        services.AddScoped<ICommandHandler<LeaveTableCommand>, LeaveTableCommandHandler>();
        services.AddScoped<ICommandHandler<StartRoundCommand, Guid>, StartRoundCommandHandler>();
        services.AddScoped<ICommandHandler<PlaceBetCommand>, PlaceBetCommandHandler>();
        services.AddScoped<ICommandHandler<CloseBettingCommand>, CloseBettingCommandHandler>();
        services.AddScoped<ICommandHandler<HitCommand>, HitCommandHandler>();
        services.AddScoped<ICommandHandler<StandCommand>, StandCommandHandler>();
        services.AddScoped<ICommandHandler<DoubleCommand>, DoubleCommandHandler>();
        services.AddScoped<ICommandHandler<SplitCommand>, SplitCommandHandler>();
        services.AddScoped<ICommandHandler<SurrenderCommand>, SurrenderCommandHandler>();
        services.AddScoped<ICommandHandler<CancelRoundCommand>, CancelRoundCommandHandler>();

        services.AddScoped<GetLobbyQueryHandler>();
        services.AddScoped<IQueryHandler<GetLobbyQuery, IReadOnlyList<LobbyTableDto>>, GetLobbyQueryHandler>();
        services.AddScoped<IQueryHandler<GetTableStateQuery, TableStateDto>, GetTableStateQueryHandler>();
        services.AddScoped<IQueryHandler<GetBalanceQuery, PlayerProfileDto>, GetBalanceQueryHandler>();
        services.AddScoped<IQueryHandler<GetPlayersQuery, IReadOnlyList<PlayerProfileDto>>, GetPlayersQueryHandler>();
        services.AddScoped<IQueryHandler<GetRoundHistoryQuery, IReadOnlyList<TableStateDto>>, GetRoundHistoryQueryHandler>();

        return services;
    }
}