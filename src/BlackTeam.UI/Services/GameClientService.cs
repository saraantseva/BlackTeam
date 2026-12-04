using BlackTeam.Contracts;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.TableRequests;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace BlackTeam.UI.Services;

public sealed class GameClientService : IAsyncDisposable
{
    private readonly NavigationManager _nav;
    private readonly GameStateStore _store;
    private HubConnection? _hub;

    public bool IsConnected => _hub?.State == HubConnectionState.Connected;

    public GameClientService(NavigationManager nav, GameStateStore store)
    {
        _nav = nav;
        _store = store;
    }

    public async Task EnsureConnectedAsync()
    {
        if (_hub is not null && _hub.State != HubConnectionState.Disconnected)
            return;

        _hub = new HubConnectionBuilder()
            .WithUrl(_nav.ToAbsoluteUri(HubMethods.HubUrl))
            .WithAutomaticReconnect()
            .Build();

        _hub.On<TableStateDto>(HubMethods.TableStateUpdated, state =>
        {
            _store.SetTableState(state);
            _ = RefreshBalanceSafeAsync();
        });

        _hub.On<IReadOnlyList<LobbyTableDto>>(HubMethods.LobbyUpdated, lobby =>
        {
            _store.SetLobby(lobby);
        });

        _hub.On<string>(HubMethods.Error, message =>
        {
            _store.SetError(message);
        });

        await _hub.StartAsync();
    }

    public async Task LoadLobbyAsync()
    {
        await EnsureConnectedAsync();
        var players = await _hub!.InvokeAsync<IReadOnlyList<PlayerProfileDto>>("GetPlayers");
        var lobby = await _hub.InvokeAsync<IReadOnlyList<LobbyTableDto>>("GetLobby");
        _store.SetPlayers(players);
        _store.SetLobby(lobby);
    }

    public async Task JoinTableAsync(Guid tableId, Guid playerId)
    {
        await EnsureConnectedAsync();
        var state = await _hub!.InvokeAsync<TableStateDto>("JoinTable", new JoinTableRequest(tableId, playerId));
        _store.SetTableState(state);
    }

    public async Task LeaveTableAsync(Guid tableId, Guid playerId)
    {
        if (!IsConnected) return;
        await _hub!.InvokeAsync("LeaveTable", new JoinTableRequest(tableId, playerId));
        _store.SetTableState(null);
    }

    public async Task StartRoundAsync(Guid tableId)
        => await InvokeSafeAsync("StartRound", new StartRoundRequest(tableId));

    public async Task PlaceBetAsync(Guid tableId, Guid roundId, Guid playerId, int seatIndex, decimal amount)
    {
        await InvokeSafeAsync("PlaceBet", new PlaceBetRequest(tableId, roundId, playerId, seatIndex, amount));
        await RefreshBalanceSafeAsync();
    }

    public async Task CloseBettingAsync(Guid tableId, Guid roundId)
        => await InvokeSafeAsync("CloseBetting", new CloseBettingRequest(tableId, roundId));

    public async Task HitAsync(Guid tableId, Guid roundId, Guid playerId, Guid handId)
        => await InvokeSafeAsync("Hit", new PlayerActionRequest(tableId, roundId, playerId, handId));

    public async Task StandAsync(Guid tableId, Guid roundId, Guid playerId, Guid handId)
        => await InvokeSafeAsync("Stand", new PlayerActionRequest(tableId, roundId, playerId, handId));

    public async Task DoubleAsync(Guid tableId, Guid roundId, Guid playerId, Guid handId)
        => await InvokeSafeAsync("Double", new PlayerActionRequest(tableId, roundId, playerId, handId));

    public async Task SplitAsync(Guid tableId, Guid roundId, Guid playerId, Guid handId)
        => await InvokeSafeAsync("Split", new PlayerActionRequest(tableId, roundId, playerId, handId));

    public async Task SurrenderAsync(Guid tableId, Guid roundId, Guid playerId, Guid handId)
        => await InvokeSafeAsync("Surrender", new PlayerActionRequest(tableId, roundId, playerId, handId));

    public async Task CancelRoundAsync(Guid tableId, Guid roundId)
        => await InvokeSafeAsync("CancelRound", new CloseBettingRequest(tableId, roundId));

    private async Task InvokeSafeAsync(string methodName, object arg)
    {
        try
        {
            await EnsureConnectedAsync();
            _store.SetError(null);
            await _hub!.InvokeAsync(methodName, arg);
        }
        catch (Exception ex)
        {
            _store.SetError(ex.Message);
        }
    }

    private async Task RefreshBalanceSafeAsync()
    {
        if (!IsConnected || _store.CurrentPlayer is null) return;
        try
        {
            var profile = await _hub!.InvokeAsync<PlayerProfileDto>("GetBalance", _store.CurrentPlayer.Id);
            _store.UpdateBalance(profile);
        }
        catch
        {
            // ну я хз чё
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_hub is not null)
        {
            await _hub.DisposeAsync();
        }
    }

    public async Task LoadPlayersAsync()
    {
        await EnsureConnectedAsync();
        var players = await _hub!.InvokeAsync<IReadOnlyList<PlayerProfileDto>>("GetPlayers");
        _store.SetPlayers(players);
    }
}