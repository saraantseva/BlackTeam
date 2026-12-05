using BlackTeam.Contracts;
using BlackTeam.Contracts.AuthRequests;
using BlackTeam.Contracts.Dtos;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;

namespace BlackTeam.UI.Services;

public sealed class GameClientService(
    NavigationManager nav,
    GameStateStore store,
    BrowserSessionStorage sessionStorage) : IAsyncDisposable
{
    private readonly NavigationManager _nav = nav;
    private readonly GameStateStore _store = store;
    private readonly BrowserSessionStorage _sessionStorage = sessionStorage;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private HubConnection? _hub;
    private string? _authToken;

    public bool IsConnected => _hub?.State == HubConnectionState.Connected;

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
                if (!string.IsNullOrWhiteSpace(_authToken))
                {
                    try
                    {
                        var profile = await _hub.InvokeAsync<PlayerProfileDto>("Authenticate", _authToken);
                        _store.SelectPlayer(profile);

                        if (_store.CurrentTable is not null)
                        {
                            var state = await _hub.InvokeAsync<TableStateDto>(
                                "JoinTable",
                                new JoinTableRequest(_store.CurrentTable.TableId));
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
            var auth = await _hub!.InvokeAsync<AuthResultDto>("Register", new RegisterRequest(username, email, password));
            _authToken = auth.Token;
            await _sessionStorage.SetSessionTokenAsync(auth.Token);
            _store.SelectPlayer(auth.Player);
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
            var auth = await _hub!.InvokeAsync<AuthResultDto>("Login", new LoginRequest(usernameOrEmail, password));
            _authToken = auth.Token;
            await _sessionStorage.SetSessionTokenAsync(auth.Token);
            _store.SelectPlayer(auth.Player);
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
        _authToken ??= await _sessionStorage.GetSessionTokenAsync();
        if (string.IsNullOrWhiteSpace(_authToken))
            return false;

        try
        {
            await EnsureConnectedAsync();
            var player = await _hub!.InvokeAsync<PlayerProfileDto>("Authenticate", _authToken);
            _store.SelectPlayer(player);
            return true;
        }
        catch
        {
            _authToken = null;
            await _sessionStorage.ClearSessionTokenAsync();
            _store.ClearPlayer();
            return false;
        }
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

        _authToken = null;
        await _sessionStorage.ClearSessionTokenAsync();
        _store.ClearPlayer();
    }

    public async Task LoadLobbyAsync()
    {
        await EnsureConnectedAsync();
        var lobby = await _hub!.InvokeAsync<IReadOnlyList<LobbyTableDto>>("GetLobby");
        _store.SetLobby(lobby);
    }

    public async Task<bool> JoinTableAsync(Guid tableId)
    {
        try
        {
            await EnsureConnectedAsync();
            _store.SetError(null);
            var state = await _hub!.InvokeAsync<TableStateDto>("JoinTable", new JoinTableRequest(tableId));
            _store.SetTableState(state);
            return true;
        }
        catch (Exception ex)
        {
            _store.SetError(CleanHubError(ex.Message));
            return false;
        }
    }

    public async Task LeaveTableAsync(Guid tableId)
    {
        try
        {
            if (IsConnected)
                await _hub!.InvokeAsync("LeaveTable", new JoinTableRequest(tableId));
        }
        catch
        {
            // Игнорируем
        }
        finally
        {
            _store.SetTableState(null);
        }
    }

    public async Task StartRoundAsync(Guid tableId)
        => await InvokeSafeAsync("StartRound", new StartRoundRequest(tableId));

    public async Task PlaceBetAsync(Guid tableId, Guid roundId, decimal amount)
        => await InvokeSafeAsync("PlaceBet", new PlaceBetRequest(tableId, roundId, amount));

    public async Task HitAsync(Guid tableId, Guid roundId, Guid handId)
        => await InvokeSafeAsync("Hit", new PlayerActionRequest(tableId, roundId, handId));

    public async Task StandAsync(Guid tableId, Guid roundId, Guid handId)
        => await InvokeSafeAsync("Stand", new PlayerActionRequest(tableId, roundId, handId));

    public async Task DoubleAsync(Guid tableId, Guid roundId, Guid handId)
        => await InvokeSafeAsync("Double", new PlayerActionRequest(tableId, roundId, handId));

    public async Task SplitAsync(Guid tableId, Guid roundId, Guid handId)
        => await InvokeSafeAsync("Split", new PlayerActionRequest(tableId, roundId, handId));

    public async Task SurrenderAsync(Guid tableId, Guid roundId, Guid handId)
        => await InvokeSafeAsync("Surrender", new PlayerActionRequest(tableId, roundId, handId));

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