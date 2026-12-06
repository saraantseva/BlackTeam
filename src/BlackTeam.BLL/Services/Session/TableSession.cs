using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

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

    public Guid TableId { get; } = tableId;
    public List<TableSeat> Seats { get; } = new();
    public GameRound? CurrentRound { get; set; }
    public Shoe? CurrentShoe { get; set; }
    public int LastRoundNumber { get; set; }
    public List<GameRound> CompletedRounds { get; } = new();

    public LobbySessionSummary GetLobbySummary()
    {
        lock (_sync)
        {
            var count = Seats.Count;
            var status = count == 0 ? null : CurrentRound?.Status.ToString();
            return new LobbySessionSummary(count, status);
        }
    }

    public IReadOnlyList<TableSeat> GetSeatsSnapshot()
    {
        lock (_sync)
        {
            return Seats.OrderBy(s => s.SeatIndex).ToList();
        }
    }

    public void MutateSeats(Action<List<TableSeat>> action)
    {
        lock (_sync)
        {
            action(Seats);
        }
    }

    public TableSeat? GetActiveHostSeat()
    {
        lock (_sync)
        {
            return Seats
                .Where(s => s.Status == SeatStatus.Active)
                .OrderBy(s => s.SeatIndex)
                .FirstOrDefault();
        }
    }

    public TableSessionSnapshot CreateSnapshot()
    {
        lock (_sync)
        {
            return new TableSessionSnapshot(
                Seats: Seats.Select(s => s.Clone()).ToList(),
                CurrentRound: CurrentRound?.Clone(),
                CurrentShoe: CurrentShoe,
                ShoeCardsDrawn: CurrentShoe?.CardsDrawn ?? 0,
                LastRoundNumber: LastRoundNumber,
                CompletedRounds: new List<GameRound>(CompletedRounds));
        }
    }

    public void RestoreSnapshot(TableSessionSnapshot snapshot)
    {
        lock (_sync)
        {
            Seats.Clear();
            Seats.AddRange(snapshot.Seats);
            CurrentRound = snapshot.CurrentRound;
            CurrentShoe = snapshot.CurrentShoe;
            CurrentShoe?.RestoreCardsDrawn(snapshot.ShoeCardsDrawn);
            LastRoundNumber = snapshot.LastRoundNumber;
            CompletedRounds.Clear();
            CompletedRounds.AddRange(snapshot.CompletedRounds);
        }
    }

    public void RecordCompletedRound(GameRound round)
    {
        lock (_sync)
        {
            CompletedRounds.Insert(0, round);
            if (CompletedRounds.Count > 20)
                CompletedRounds.RemoveAt(CompletedRounds.Count - 1);
        }
    }

    public IReadOnlyList<GameRound> GetCompletedRoundsSnapshot(int take)
    {
        lock (_sync)
        {
            return CompletedRounds.Take(take).ToList();
        }
    }

    public (bool Removed, IReadOnlyList<TableSeat> RemainingSeats) RemoveSeat(Guid playerId)
    {
        lock (_sync)
        {
            var seat = Seats.FirstOrDefault(s => s.PlayerId == playerId);
            if (seat is null)
                return (false, Seats.OrderBy(s => s.SeatIndex).ToList());

            Seats.Remove(seat);
            return (true, Seats.OrderBy(s => s.SeatIndex).ToList());
        }
    }
}
