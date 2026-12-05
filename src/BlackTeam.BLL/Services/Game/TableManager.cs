using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Services.Session;

namespace BlackTeam.BLL.Services.Game;

public sealed class TableManager(ITableSessionStore sessionStore)
{
    public const int MaxSeats = 7;

    public IReadOnlyList<TableSeat> GetSeats(Guid tableId)
        => sessionStore.Get(tableId)?.GetSeatsSnapshot() ?? [];

    public LobbySessionSummary GetLobbySummary(Guid tableId)
        => sessionStore.Get(tableId)?.GetLobbySummary() ?? new LobbySessionSummary(0, null);

    public IReadOnlyList<TableSeat> Join(Guid tableId, Guid playerId)
    {
        var session = sessionStore.GetOrCreate(tableId);
        session.MutateSeats(seats =>
        {
            var existing = seats.FirstOrDefault(s => s.PlayerId == playerId);
            if (existing is not null)
            {
                existing.MarkActive();
                return;
            }

            var taken = seats.Select(s => s.SeatIndex).ToHashSet();
            var freeIndex = Enumerable.Range(0, MaxSeats).FirstOrDefault(i => !taken.Contains(i), -1);
            if (freeIndex < 0)
                throw new InvalidOperationException("Table is full.");

            seats.Add(new TableSeat(tableId, playerId, freeIndex));
        });

        return session.GetSeatsSnapshot();
    }

    public bool MarkDisconnected(Guid tableId, Guid playerId, DateTime utcNow)
    {
        var session = sessionStore.Get(tableId);
        if (session is null) return false;

        var marked = false;
        session.MutateSeats(seats =>
        {
            var seat = seats.FirstOrDefault(s => s.PlayerId == playerId);
            if (seat is null) return;
            seat.MarkDisconnected(utcNow);
            marked = true;
        });

        return marked;
    }

    public (bool Removed, IReadOnlyList<TableSeat> RemainingSeats) Leave(Guid tableId, Guid playerId)
    {
        var session = sessionStore.Get(tableId);
        if (session is null)
            return (false, []);

        var removed = false;
        session.MutateSeats(seats =>
        {
            var seat = seats.FirstOrDefault(s => s.PlayerId == playerId);
            if (seat is null) return;
            seats.Remove(seat);
            removed = true;
        });

        return (removed, session.GetSeatsSnapshot());
    }
}
