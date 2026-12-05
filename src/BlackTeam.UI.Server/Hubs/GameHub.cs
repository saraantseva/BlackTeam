using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Commands;
using BlackTeam.BLL.Commands.DisconnectFromTable;
using BlackTeam.BLL.Queries;
using BlackTeam.Contracts;
using BlackTeam.Contracts.AuthRequests;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.TableRequests;
using MediatR;
using Microsoft.AspNetCore.SignalR;

namespace BlackTeam.UI.Server.Hubs;

public sealed class GameHub(
    IConnectionRegistry connections,
    ISender sender) : Hub<IGameClient>
{
    public Task<IReadOnlyList<PlayerProfileDto>> GetPlayers()
        => sender.Send(new GetPlayersQuery());

    public Task<PlayerProfileDto> GetBalance(Guid playerId)
        => sender.Send(new GetBalanceQuery(playerId));

    public Task<IReadOnlyList<LobbyTableDto>> GetLobby()
        => sender.Send(new GetLobbyQuery());

    public Task<TableStateDto> GetTableState(Guid tableId)
        => sender.Send(new GetTableStateQuery(tableId));

    public Task<IReadOnlyList<TableStateDto>> GetRoundHistory(Guid tableId, int take = 10)
        => sender.Send(new GetRoundHistoryQuery(tableId, take));

    public async Task<PlayerProfileDto> Register(RegisterRequest req)
    {
        try
        {
            var profile = await sender.Send(new RegisterCommand(req.Username, req.Email, req.Password));
            connections.Register(Context.ConnectionId, profile.Id);
            return profile;
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task<PlayerProfileDto> Login(LoginRequest req)
    {
        try
        {
            var profile = await sender.Send(new LoginCommand(req.UsernameOrEmail, req.Password));
            connections.Register(Context.ConnectionId, profile.Id);
            return profile;
        }
        catch (Exception ex)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task Authenticate(Guid playerId)
    {
        await sender.Send(new GetBalanceQuery(playerId));
        connections.Register(Context.ConnectionId, playerId);
    }

    public Task ClearSession()
    {
        connections.Remove(Context.ConnectionId);
        return Task.CompletedTask;
    }

    public async Task<TableStateDto> JoinTable(JoinTableRequest req)
    {
        try
        {
            var existing = connections.Get(Context.ConnectionId);
            if (existing is not null && existing.PlayerId != Guid.Empty && existing.PlayerId != req.PlayerId)
                throw new InvalidOperationException("Player session mismatch.");

            connections.Register(Context.ConnectionId, req.PlayerId);
            connections.SetTable(Context.ConnectionId, req.TableId);
            await Groups.AddToGroupAsync(Context.ConnectionId, HubMethods.TableGroup(req.TableId));

            return await sender.Send(new JoinTableCommand(req.TableId, req.PlayerId));
        }
        catch (Exception ex)
        {
            connections.SetTable(Context.ConnectionId, null);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubMethods.TableGroup(req.TableId));
            await Clients.Caller.Error(ex.Message);
            throw new HubException(ex.Message);
        }
    }

    public async Task LeaveTable(JoinTableRequest req)
    {
        await ExecuteSafeAsync(async () =>
        {
            var playerId = RequirePlayer(req.PlayerId);
            await sender.Send(new LeaveTableCommand(req.TableId, playerId));
            connections.SetTable(Context.ConnectionId, null);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubMethods.TableGroup(req.TableId));
        });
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
            var playerId = RequirePlayer(req.PlayerId);
            return sender.Send(
                new PlaceBetCommand(req.TableId, req.RoundId, playerId, req.SeatIndex, req.Amount));
        });

    public Task CloseBetting(CloseBettingRequest req)
        => ExecuteSafeAsync(() =>
        {
            RequireTableSession(req.TableId);
            return sender.Send(new CloseBettingCommand(req.TableId, req.RoundId));
        });

    public Task Hit(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequirePlayer(req.PlayerId);
            return sender.Send(new HitCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task Stand(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequirePlayer(req.PlayerId);
            return sender.Send(new StandCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task Double(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequirePlayer(req.PlayerId);
            return sender.Send(new DoubleCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task Split(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequirePlayer(req.PlayerId);
            return sender.Send(new SplitCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task Surrender(PlayerActionRequest req)
        => ExecuteSafeAsync(() =>
        {
            var playerId = RequirePlayer(req.PlayerId);
            return sender.Send(new SurrenderCommand(req.TableId, req.RoundId, playerId, req.HandId));
        });

    public Task CancelRound(CloseBettingRequest req)
        => ExecuteSafeAsync(() =>
        {
            RequireTableSession(req.TableId);
            return sender.Send(new CancelRoundCommand(req.TableId, req.RoundId));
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

    private Guid RequirePlayer(Guid requestedPlayerId)
    {
        var info = connections.Get(Context.ConnectionId);
        if (info is null || info.PlayerId == Guid.Empty)
            throw new InvalidOperationException("Player session is not authenticated.");

        if (info.PlayerId != requestedPlayerId)
            throw new InvalidOperationException("Player session mismatch.");

        return info.PlayerId;
    }

    private void RequireTableSession(Guid tableId)
    {
        var info = connections.Get(Context.ConnectionId);
        if (info is null || info.PlayerId == Guid.Empty)
            throw new InvalidOperationException("Player session is not authenticated.");

        if (info.TableId != tableId)
            throw new InvalidOperationException("Player is not seated at this table.");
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