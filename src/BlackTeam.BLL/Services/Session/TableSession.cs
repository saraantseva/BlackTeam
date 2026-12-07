using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Options;

namespace BlackTeam.BLL.Services.Session;

public sealed record LobbySessionSummary(int PlayersCount, string? CurrentRoundStatus);

public sealed record TableSessionSnapshot(
    List<TableSeat> Seats,
    GameRound? CurrentRound,
    Shoe? CurrentShoe,
    int ShoeCardsDrawn,
    int LastRoundNumber,
    List<GameRound> CompletedRounds);

public sealed class TableSession(Guid tableId)
{
    private readonly Lock _sync = new();
    private GameRound? _currentRound;
    private Shoe? _currentShoe;
    private int _lastRoundNumber;

    public Guid TableId { get; } = tableId;
    public List<TableSeat> Seats { get; } = new();
    public List<GameRound> CompletedRounds { get; } = new();

    public GameRound? CurrentRound
    {
        get { lock (_sync) return _currentRound; }
        set { lock (_sync) _currentRound = value; }
    }

    public Shoe? CurrentShoe
    {
        get { lock (_sync) return _currentShoe; }
        set { lock (_sync) _currentShoe = value; }
    }

    public int LastRoundNumber
    {
        get { lock (_sync) return _lastRoundNumber; }
        set { lock (_sync) _lastRoundNumber = value; }
    }

    public LobbySessionSummary GetLobbySummary()
    {
        lock (_sync)
        {
            var count = Seats.Count;
            var status = count == 0 ? null : _currentRound?.Status.ToString();
            return new LobbySessionSummary(count, status);
        }
    }

    public IReadOnlyList<TableSeat> GetSeatsSnapshot()
    {
        lock (_sync)
        {
            return Seats
                .OrderBy(s => s.SeatIndex)
                .Select(s => s.Clone())
                .ToList();
        }
    }

    public void MutateSeats(Action<List<TableSeat>> action)
    {
        lock (_sync)
        {
            action(Seats);
        }
    }

    public void MarkSeatActive(Guid playerId)
    {
        lock (_sync)
        {
            var seat = Seats.FirstOrDefault(s => s.PlayerId == playerId);
            seat?.MarkActive();
        }
    }

    public TableSeat? GetActiveHostSeat()
    {
        lock (_sync)
        {
            return Seats
                .Where(s => s.Status == SeatStatus.Active)
                .OrderBy(s => s.SeatIndex)
                .FirstOrDefault()
                ?.Clone();
        }
    }

    public bool HasPendingTimeouts(DateTime utcNow, TableTimeoutOptions timeouts)
    {
        lock (_sync)
        {
            var hasExpiredSeat = Seats.Any(s =>
                s.Status == SeatStatus.Disconnected
                && s.DisconnectedAt.HasValue
                && utcNow - s.DisconnectedAt.Value >= timeouts.DisconnectGracePeriod);

            if (hasExpiredSeat)
                return true;

            if (_currentRound is null)
                return false;

            return _currentRound.Status switch
            {
                RoundStatus.Betting => utcNow - _currentRound.PhaseStartedAt >= timeouts.BettingTimeout,
                RoundStatus.PlayerTurn => _currentRound.ActiveHand is not null &&
                                          utcNow - _currentRound.PhaseStartedAt >= timeouts.PlayerTurnTimeout,
                _ => false
            };
        }
    }

    public TableSessionSnapshot CreateSnapshot()
    {
        lock (_sync)
        {
            return new TableSessionSnapshot(
                Seats: Seats.Select(s => s.Clone()).ToList(),
                CurrentRound: _currentRound?.Clone(),
                CurrentShoe: _currentShoe,
                ShoeCardsDrawn: _currentShoe?.CardsDrawn ?? 0,
                LastRoundNumber: _lastRoundNumber,
                CompletedRounds: CompletedRounds.Select(r => r.Clone()).ToList());
        }
    }

    public void RestoreSnapshot(TableSessionSnapshot snapshot)
    {
        lock (_sync)
        {
            Seats.Clear();
            Seats.AddRange(snapshot.Seats);
            _currentRound = snapshot.CurrentRound;
            _currentShoe = snapshot.CurrentShoe;
            _currentShoe?.RestoreCardsDrawn(snapshot.ShoeCardsDrawn);
            _lastRoundNumber = snapshot.LastRoundNumber;
            CompletedRounds.Clear();
            CompletedRounds.AddRange(snapshot.CompletedRounds);
        }
    }

    public void RecordCompletedRound(GameRound round)
    {
        lock (_sync)
        {
            CompletedRounds.Insert(0, round.Clone());
            if (CompletedRounds.Count > 20)
                CompletedRounds.RemoveAt(CompletedRounds.Count - 1);
        }
    }

    public IReadOnlyList<GameRound> GetCompletedRoundsSnapshot(int take)
    {
        lock (_sync)
        {
            return CompletedRounds.Take(take).Select(r => r.Clone()).ToList();
        }
    }

    public (bool Removed, IReadOnlyList<TableSeat> RemainingSeats) RemoveSeat(Guid playerId)
    {
        lock (_sync)
        {
            var seat = Seats.FirstOrDefault(s => s.PlayerId == playerId);
            if (seat is null)
            {
                return (false, Seats.OrderBy(s => s.SeatIndex).Select(s => s.Clone()).ToList());
            }

            Seats.Remove(seat);
            return (true, Seats.OrderBy(s => s.SeatIndex).Select(s => s.Clone()).ToList());
        }
    }
}