using BlackTeam.Contracts;
using BlackTeam.Contracts.AuthRequests;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.TableRequests;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace BlackTeam.UI.Services;

public sealed class GameClientService : IAsyncDisposable
{
    private readonly NavigationManager _nav;
    private readonly GameStateStore _store;
    private readonly BrowserSessionStorage _sessionStorage;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private HubConnection? _hub;

    public bool IsConnected => _hub?.State == HubConnectionState.Connected;

    public GameClientService(
        NavigationManager nav,
        GameStateStore store,
        BrowserSessionStorage sessionStorage)
    {
        _nav = nav;
        _store = store;
        _sessionStorage = sessionStorage;
    }

    public async Task EnsureConnectedAsync()
    {
        if (_hub is not null && _hub.State != HubConnectionState.Disconnected)
            return;

        await _connectLock.WaitAsync();
        try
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

            _hub.Reconnected += async _ =>
            {
                if (_store.CurrentPlayer is not null)
                {
                    try
                    {
                        await _hub.InvokeAsync("Authenticate", _store.CurrentPlayer.Id);
                        if (_store.CurrentTable is not null)
                        {
                            var state = await _hub.InvokeAsync<TableStateDto>(
                                "JoinTable",
                                new JoinTableRequest(_store.CurrentTable.TableId, _store.CurrentPlayer.Id));
                            _store.SetTableState(state);
                        }
                    }
                    catch
                    {
                        // Игнорируем ошибку автореконнекта
                    }
                }
            };

            await _hub.StartAsync();
        }
        finally
        {
            _connectLock.Release();
        }
    }

    public async Task<bool> RegisterAsync(string username, string email, string password)
    {
        try
        {
            await EnsureConnectedAsync();
            _store.SetError(null);
            var profile = await _hub!.InvokeAsync<PlayerProfileDto>("Register", new RegisterRequest(username, email, password));
            await _sessionStorage.SetPlayerIdAsync(profile.Id);
            _store.SelectPlayer(profile);
            return true;
        }
        catch (Exception ex)
        {
            _store.SetError(CleanHubError(ex.Message));
            return false;
        }
    }

    public async Task<bool> LoginAsync(string usernameOrEmail, string password)
    {
        try
        {
            await EnsureConnectedAsync();
            _store.SetError(null);
            var profile = await _hub!.InvokeAsync<PlayerProfileDto>("Login", new LoginRequest(usernameOrEmail, password));
            await _sessionStorage.SetPlayerIdAsync(profile.Id);
            _store.SelectPlayer(profile);
            return true;
        }
        catch (Exception ex)
        {
            _store.SetError(CleanHubError(ex.Message));
            return false;
        }
    }

    public async Task<bool> TryRestoreSessionAsync()
    {
        if (_store.CurrentPlayer is not null)
        {
            await EnsureConnectedAsync();
            await _hub!.InvokeAsync("Authenticate", _store.CurrentPlayer.Id);
            return true;
        }

        var savedId = await _sessionStorage.GetPlayerIdAsync();
        if (!savedId.HasValue)
            return false;

        await EnsureConnectedAsync();
        var players = await _hub!.InvokeAsync<IReadOnlyList<PlayerProfileDto>>("GetPlayers");
        _store.SetPlayers(players);

        var player = players.FirstOrDefault(p => p.Id == savedId.Value);
        if (player is null)
        {
            await _sessionStorage.ClearPlayerIdAsync();
            return false;
        }

        await _hub.InvokeAsync("Authenticate", player.Id);
        _store.SelectPlayer(player);
        return true;
    }

    public async Task ClearPlayerSessionAsync()
    {
        if (IsConnected)
        {
            try
            {
                await _hub!.InvokeAsync("ClearSession");
            }
            catch
            {
                // Игнорируем
            }
        }

        await _sessionStorage.ClearPlayerIdAsync();
        _store.ClearPlayer();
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
        await RefreshBalanceSafeAsync();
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
            _store.SetError(CleanHubError(ex.Message));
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
            // Игнорируем ошибку обновления баланса
        }
    }

    private static string CleanHubError(string message)
    {
        const string prefix = "An unexpected error occurred invoking";
        var idx = message.IndexOf("HubException:", StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
            return message[(idx + "HubException:".Length)..].Trim();
        return message.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? "Ошибка выполнения запроса." : message;
    }

    public async ValueTask DisposeAsync()
    {
        if (_hub is not null)
            await _hub.DisposeAsync();
        _connectLock.Dispose();
    }
}
