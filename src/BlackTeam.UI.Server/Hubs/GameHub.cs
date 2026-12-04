using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Abstractions.Messaging;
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
using BlackTeam.Contracts;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.TableRequests;
using Microsoft.AspNetCore.SignalR;

namespace BlackTeam.UI.Server.Hubs;

public sealed class GameHub(
    IConnectionRegistry connections,
    IQueryHandler<GetPlayersQuery, IReadOnlyList<PlayerProfileDto>> getPlayers,
    IQueryHandler<GetBalanceQuery, PlayerProfileDto> getBalance,
    IQueryHandler<GetLobbyQuery, IReadOnlyList<LobbyTableDto>> getLobby,
    IQueryHandler<GetTableStateQuery, TableStateDto> getTableState,
    IQueryHandler<GetRoundHistoryQuery, IReadOnlyList<TableStateDto>> getHistory,
    ICommandHandler<JoinTableCommand> joinTable,
    ICommandHandler<LeaveTableCommand> leaveTable,
    ICommandHandler<StartRoundCommand, Guid> startRound,
    ICommandHandler<PlaceBetCommand> placeBet,
    ICommandHandler<CloseBettingCommand> closeBetting,
    ICommandHandler<HitCommand> hit,
    ICommandHandler<StandCommand> stand,
    ICommandHandler<DoubleCommand> @double,
    ICommandHandler<SplitCommand> split,
    ICommandHandler<SurrenderCommand> surrender,
    ICommandHandler<CancelRoundCommand> cancelRound) : Hub<IGameClient>
{
    public Task<IReadOnlyList<PlayerProfileDto>> GetPlayers()
        => getPlayers.HandleAsync(new GetPlayersQuery());

    public Task<PlayerProfileDto> GetBalance(Guid playerId)
        => getBalance.HandleAsync(new GetBalanceQuery(playerId));

    public Task<IReadOnlyList<LobbyTableDto>> GetLobby()
        => getLobby.HandleAsync(new GetLobbyQuery());

    public Task<TableStateDto> GetTableState(Guid tableId)
        => getTableState.HandleAsync(new GetTableStateQuery(tableId));

    public Task<IReadOnlyList<TableStateDto>> GetRoundHistory(Guid tableId, int take = 10)
        => getHistory.HandleAsync(new GetRoundHistoryQuery(tableId, take));

    public async Task<TableStateDto> JoinTable(JoinTableRequest req)
    {
        try
        {
            await joinTable.HandleAsync(new JoinTableCommand(req.TableId, req.PlayerId));

            connections.Register(Context.ConnectionId, req.PlayerId);
            connections.SetTable(Context.ConnectionId, req.TableId);

            await Groups.AddToGroupAsync(Context.ConnectionId, HubMethods.TableGroup(req.TableId));
            return await getTableState.HandleAsync(new GetTableStateQuery(req.TableId));
        }
        catch (Exception ex)
        {
            await Clients.Caller.Error(ex.Message);
            throw new HubException(ex.Message);
        }
    }

    public async Task LeaveTable(JoinTableRequest req)
    {
        await ExecuteSafeAsync(async () =>
        {
            await leaveTable.HandleAsync(new LeaveTableCommand(req.TableId, req.PlayerId));
            connections.SetTable(Context.ConnectionId, null);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubMethods.TableGroup(req.TableId));
        });
    }

    public Task StartRound(StartRoundRequest req)
        => ExecuteSafeAsync(() => startRound.HandleAsync(new StartRoundCommand(req.TableId)));

    public Task PlaceBet(PlaceBetRequest req)
        => ExecuteSafeAsync(() => placeBet.HandleAsync(
            new PlaceBetCommand(req.TableId, req.RoundId, req.PlayerId, req.SeatIndex, req.Amount)));

    public Task CloseBetting(CloseBettingRequest req)
        => ExecuteSafeAsync(() => closeBetting.HandleAsync(new CloseBettingCommand(req.TableId, req.RoundId)));

    public Task Hit(PlayerActionRequest req)
        => ExecuteSafeAsync(() => hit.HandleAsync(
            new HitCommand(req.TableId, req.RoundId, req.PlayerId, req.HandId)));

    public Task Stand(PlayerActionRequest req)
        => ExecuteSafeAsync(() => stand.HandleAsync(
            new StandCommand(req.TableId, req.RoundId, req.PlayerId, req.HandId)));

    public Task Double(PlayerActionRequest req)
        => ExecuteSafeAsync(() => @double.HandleAsync(
            new DoubleCommand(req.TableId, req.RoundId, req.PlayerId, req.HandId)));

    public Task Split(PlayerActionRequest req)
        => ExecuteSafeAsync(() => split.HandleAsync(
            new SplitCommand(req.TableId, req.RoundId, req.PlayerId, req.HandId)));

    public Task Surrender(PlayerActionRequest req)
        => ExecuteSafeAsync(() => surrender.HandleAsync(
            new SurrenderCommand(req.TableId, req.RoundId, req.PlayerId, req.HandId)));

    public Task CancelRound(CloseBettingRequest req)
        => ExecuteSafeAsync(() => cancelRound.HandleAsync(new CancelRoundCommand(req.TableId, req.RoundId)));

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var info = connections.Remove(Context.ConnectionId);
        if (info is { TableId: not null } && info.PlayerId != Guid.Empty)
        {
            try
            {
                await leaveTable.HandleAsync(new LeaveTableCommand(info.TableId.Value, info.PlayerId));
            }
            catch
            {
                // не ну я хз
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    private async Task ExecuteSafeAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            await Clients.Caller.Error(ex.Message);
        }
    }
}