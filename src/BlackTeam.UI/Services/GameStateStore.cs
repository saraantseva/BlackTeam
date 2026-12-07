using BlackTeam.Contracts.Dtos;

namespace BlackTeam.UI.Services;

public sealed class GameStateStore
{
    public PlayerProfileDto? CurrentPlayer { get; private set; }
    public IReadOnlyList<LobbyTableDto> LobbyTables { get; private set; } = Array.Empty<LobbyTableDto>();
    public TableStateDto? CurrentTable { get; private set; }
    public string? ErrorMessage { get; private set; }

    public event Action? OnChange;

    public void SelectPlayer(PlayerProfileDto player)
    {
        CurrentPlayer = player;
        ErrorMessage = null;
        Notify();
    }

    public void UpdateBalance(PlayerProfileDto updated)
    {
        if (CurrentPlayer?.Id == updated.Id)
        {
            CurrentPlayer = updated;
            Notify();
        }
    }

    public void SetLobby(IReadOnlyList<LobbyTableDto> tables)
    {
        LobbyTables = tables;
        Notify();
    }

    public void SetTableState(TableStateDto? state)
    {
        var tableChanged = state is null || CurrentTable?.TableId != state.TableId;
        CurrentTable = state;

        if (tableChanged)
            ErrorMessage = null;

        if (state is not null && CurrentPlayer is not null)
        {
            var me = state.SeatedPlayers.FirstOrDefault(p => p.PlayerId == CurrentPlayer.Id);
            if (me is not null)
                CurrentPlayer = CurrentPlayer with { Bankroll = me.Bankroll };
        }

        Notify();
    }

    public void SetError(string? message)
    {
        ErrorMessage = message;
        Notify();
    }

    public void ClearPlayer()
    {
        CurrentPlayer = null;
        CurrentTable = null;
        ErrorMessage = null;
        Notify();
    }

    private void Notify() => OnChange?.Invoke();
}