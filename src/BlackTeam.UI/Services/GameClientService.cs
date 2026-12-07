using BlackTeam.Contracts;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.Requests;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.SignalR.Client;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BlackTeam.UI.Services;

public sealed class GameClientService(
    NavigationManager nav,
    HttpClient http,
    GameStateStore store,
    BrowserSessionStorage sessionStorage) : IAsyncDisposable
{
    private readonly NavigationManager _nav = nav;
    private readonly HttpClient _http = http;
    private readonly GameStateStore _store = store;
    private readonly BrowserSessionStorage _sessionStorage = sessionStorage;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private HubConnection? _hub;
    private string? _authToken;

    public bool IsConnected => _hub?.State == HubConnectionState.Connected;

    public async Task EnsureConnectedAsync()
    {
        if (string.IsNullOrWhiteSpace(_authToken))
            throw new InvalidOperationException("Player session is not authenticated.");

        if (_hub is not null && _hub.State != HubConnectionState.Disconnected)
            return;

        await _connectLock.WaitAsync();
        try
        {
            if (string.IsNullOrWhiteSpace(_authToken))
                throw new InvalidOperationException("Player session is not authenticated.");

            if (_hub is not null)
            {
                if (_hub.State != HubConnectionState.Disconnected)
                    return;

                await _hub.DisposeAsync();
                _hub = null;
            }

            _hub = new HubConnectionBuilder()
                .WithUrl(_nav.ToAbsoluteUri(HubMethods.HubUrl), options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult(_authToken);
                })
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
                if (string.IsNullOrWhiteSpace(_authToken))
                    return;

                try
                {
                    if (_store.CurrentTable is { } table)
                    {
                        var state = await _hub.InvokeAsync<TableStateDto>(
                            "JoinTable",
                            new JoinTableRequest(table.TableId));
                        _store.SetTableState(state);
                    }
                }
                catch (Exception ex)
                {
                    _store.SetTableState(null);
                    _store.SetError(CleanHubError(ex.Message));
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
            _store.SetError(null);
            await DisconnectHubAsync();

            using var response = await _http.PostAsJsonAsync(
                "api/auth/register",
                new RegisterRequest(username, email, password));

            if (!response.IsSuccessStatusCode)
            {
                _store.SetError(await ReadErrorMessageAsync(response));
                return false;
            }

            var auth = await response.Content.ReadFromJsonAsync<AuthResultDto>();
            if (auth is null)
            {
                _store.SetError("Ошибка чтения ответа сервера.");
                return false;
            }

            _authToken = auth.Token;
            await _sessionStorage.SetSessionTokenAsync(auth.Token);
            _store.SelectPlayer(auth.Player);
            return true;
        }
        catch (Exception ex)
        {
            _store.SetError(ex.Message);
            return false;
        }
    }

    public async Task<bool> LoginAsync(string usernameOrEmail, string password)
    {
        try
        {
            _store.SetError(null);
            await DisconnectHubAsync();

            using var response = await _http.PostAsJsonAsync(
                "api/auth/login",
                new LoginRequest(usernameOrEmail, password));

            if (!response.IsSuccessStatusCode)
            {
                _store.SetError(await ReadErrorMessageAsync(response));
                return false;
            }

            var auth = await response.Content.ReadFromJsonAsync<AuthResultDto>();
            if (auth is null)
            {
                _store.SetError("Ошибка чтения ответа сервера.");
                return false;
            }

            _authToken = auth.Token;
            await _sessionStorage.SetSessionTokenAsync(auth.Token);
            _store.SelectPlayer(auth.Player);
            return true;
        }
        catch (Exception ex)
        {
            _store.SetError(ex.Message);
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
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _authToken);

            using var response = await _http.SendAsync(request);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden ||
                !response.IsSuccessStatusCode)
            {
                await ClearLocalSessionAsync();
                return false;
            }

            var player = await response.Content.ReadFromJsonAsync<PlayerProfileDto>();
            if (player is null)
            {
                await ClearLocalSessionAsync();
                return false;
            }

            _store.SelectPlayer(player);
            return true;
        }
        catch
        {
            await ClearLocalSessionAsync();
            return false;
        }
    }

    public async Task ClearPlayerSessionAsync()
    {
        await DisconnectHubAsync();
        await ClearLocalSessionAsync();
    }

    public async Task LoadLobbyAsync()
    {
        try
        {
            await EnsureConnectedAsync();
            _store.SetError(null);
            var lobby = await _hub!.InvokeAsync<IReadOnlyList<LobbyTableDto>>("GetLobby");
            _store.SetLobby(lobby);
        }
        catch (Exception ex)
        {
            _store.SetError(CleanHubError(ex.Message));
        }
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
            {
                var updatedProfile = await _hub!.InvokeAsync<PlayerProfileDto?>(
                    "LeaveTable",
                    new JoinTableRequest(tableId));

                if (updatedProfile is not null)
                    _store.UpdateBalance(updatedProfile);
            }
        }
        catch
        {
            // Игнорируем ошибку сети при выходе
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

    private async Task DisconnectHubAsync()
    {
        await _connectLock.WaitAsync();
        try
        {
            if (_hub is null)
                return;

            try
            {
                if (_hub.State != HubConnectionState.Disconnected)
                    await _hub.StopAsync();
            }
            catch
            {
                // Игнорируем ошибки остановки разорванного соединения
            }
            finally
            {
                await _hub.DisposeAsync();
                _hub = null;
            }
        }
        finally
        {
            _connectLock.Release();
        }
    }

    private async Task ClearLocalSessionAsync()
    {
        _authToken = null;
        await _sessionStorage.ClearSessionTokenAsync();
        _store.ClearPlayer();
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>();
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
                return problem.Detail;
            if (!string.IsNullOrWhiteSpace(problem?.Title))
                return problem.Title;
        }
        catch
        {
            // Тело ответа не является JSON ProblemDetails
        }

        return $"Ошибка запроса ({(int)response.StatusCode}).";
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
        await DisconnectHubAsync();
        _connectLock.Dispose();
    }

    private sealed record ProblemDetailsResponse(string? Title, string? Detail);
}