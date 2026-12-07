using BlackTeam.BLL.Commands.PlayerTurnCommands;
using BlackTeam.BLL.Commands.TableCommands;
using BlackTeam.BLL.Commands.TableRoundCommands;
using BlackTeam.BLL.Queries;
using BlackTeam.Contracts;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.Requests;
using BlackTeam.UI.Server.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BlackTeam.UI.Server.Hubs;

[Authorize]
public sealed class GameHub(
    IConnectionRegistry connections,
    ISender sender) : Hub<IGameClient>
{
    private Guid CurrentPlayerId =>
        Guid.TryParse(Context.UserIdentifier, out var playerId) && playerId != Guid.Empty
            ? playerId
            : throw new HubException("Player session is not authenticated.");

    public override async Task OnConnectedAsync()
    {
        connections.Register(Context.ConnectionId, CurrentPlayerId);
        await base.OnConnectedAsync();
    }

    public async Task<PlayerProfileDto> GetBalance()
    {
        try
        {
            return await sender.Send(new GetBalanceQuery(CurrentPlayerId));
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task<IReadOnlyList<LobbyTableDto>> GetLobby()
    {
        try
        {
            return await sender.Send(new GetLobbyQuery());
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task<TableStateDto> GetTableState(Guid tableId)
    {
        try
        {
            return await sender.Send(new GetTableStateQuery(tableId));
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task<IReadOnlyList<TableStateDto>> GetRoundHistory(Guid tableId, int take = 10)
    {
        try
        {
            return await sender.Send(new GetRoundHistoryQuery(tableId, take));
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task<TableStateDto> JoinTable(JoinTableRequest req)
    {
        var addedToTargetGroup = false;

        try
        {
            var playerId = CurrentPlayerId;
            connections.Register(Context.ConnectionId, playerId);

            var previousTableId = connections.Get(Context.ConnectionId)?.TableId;
            if (previousTableId is { } prevId && prevId != req.TableId)
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubMethods.TableGroup(prevId));
                connections.SetTable(Context.ConnectionId, null);

                if (!connections.HasActiveConnectionForTable(playerId, prevId, Context.ConnectionId))
                {
                    await sender.Send(new LeaveTableCommand(prevId, playerId));
                }
            }

            connections.SetTable(Context.ConnectionId, req.TableId);
            await Groups.AddToGroupAsync(Context.ConnectionId, HubMethods.TableGroup(req.TableId));
            addedToTargetGroup = true;

            return await sender.Send(new JoinTableCommand(req.TableId, playerId));
        }
        catch (Exception ex)
        {
            if (addedToTargetGroup)
            {
                connections.SetTable(Context.ConnectionId, null);
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubMethods.TableGroup(req.TableId));
            }

            throw new HubException(ex.Message);
        }
    }

    public async Task<PlayerProfileDto?> LeaveTable(JoinTableRequest req)
    {
        try
        {
            var playerId = RequireTableSession(req.TableId);

            await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubMethods.TableGroup(req.TableId));
            connections.SetTable(Context.ConnectionId, null);

            if (!connections.HasActiveConnectionForTable(playerId, req.TableId, Context.ConnectionId))
            {
                await sender.Send(new LeaveTableCommand(req.TableId, playerId));
            }

            return await sender.Send(new GetBalanceQuery(playerId));
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public Task StartRound(StartRoundRequest req)
        => ExecuteSafeAsync(() =>
        {
            RequireTableSession(req.TableId);
            return sender.Send(new StartRoundCommand(req.TableId));
        });

    public Task PlaceBet(PlaceBetRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequireTableSession(req.TableId);
            return sender.Send(new PlaceBetCommand(req.TableId, req.RoundId, playerId, req.Amount));
        });

    public Task Hit(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequireTableSession(req.TableId);
            return sender.Send(new HitCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task Stand(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequireTableSession(req.TableId);
            return sender.Send(new StandCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task Double(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequireTableSession(req.TableId);
            return sender.Send(new DoubleCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task Split(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequireTableSession(req.TableId);
            return sender.Send(new SplitCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task Surrender(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequireTableSession(req.TableId);
            return sender.Send(new SurrenderCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var info = connections.Remove(Context.ConnectionId);
        if (info is { TableId: not null } && info.PlayerId != Guid.Empty)
        {
            var stillConnectedElsewhere = connections.HasActiveConnectionForTable(
                info.PlayerId, info.TableId.Value, Context.ConnectionId);

            if (!stillConnectedElsewhere)
            {
                try
                {
                    await sender.Send(new DisconnectFromTableCommand(info.TableId.Value, info.PlayerId));
                }
                catch
                {
                    // Игрок уже мог покинуть стол
                }
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    private Guid RequireTableSession(Guid tableId)
    {
        var playerId = CurrentPlayerId;
        var info = connections.Get(Context.ConnectionId);

        if (info is null || info.TableId != tableId)
            throw new InvalidOperationException("Player is not seated at this table.");

        return playerId;
    }

    private static async Task ExecuteSafeAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }
}