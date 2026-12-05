using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.DAL.Entities2;

namespace BlackTeam.BLL.Services;

public sealed class TableManager(ITableSessionStore sessionStore)
{
    public const int MaxSeats = 7;

    public IReadOnlyList<TableSeat> GetSeats(Guid tableId)
        => sessionStore.Get(tableId)?.Seats.OrderBy(s => s.SeatIndex).ToList() ?? [];

    public IReadOnlyList<TableSeat> Join(Guid tableId, Guid playerId)
    {
        var session = sessionStore.GetOrCreate(tableId);
        var existing = session.Seats.FirstOrDefault(s => s.PlayerId == playerId);
        if (existing is not null)
        {
            existing.MarkActive();
            return session.Seats.OrderBy(s => s.SeatIndex).ToList();
        }

        var taken = session.Seats.Select(s => s.SeatIndex).ToHashSet();
        var freeIndex = Enumerable.Range(0, MaxSeats).FirstOrDefault(i => !taken.Contains(i), -1);
        if (freeIndex < 0)
            throw new InvalidOperationException("Table is full.");

        session.Seats.Add(new TableSeat(tableId, playerId, freeIndex));
        return session.Seats.OrderBy(s => s.SeatIndex).ToList();
    }

    public bool MarkDisconnected(Guid tableId, Guid playerId, DateTime utcNow)
    {
        var session = sessionStore.Get(tableId);
        var seat = session?.Seats.FirstOrDefault(s => s.PlayerId == playerId);
        if (seat is null) return false;

        seat.MarkDisconnected(utcNow);
        return true;
    }

    public (bool Removed, IReadOnlyList<TableSeat> RemainingSeats) Leave(Guid tableId, Guid playerId)
    {
        var session = sessionStore.Get(tableId);
        if (session is null)
            return (false, []);

        var seat = session.Seats.FirstOrDefault(s => s.PlayerId == playerId);
        if (seat is null)
            return (false, session.Seats.OrderBy(s => s.SeatIndex).ToList());

        session.Seats.Remove(seat);
        return (true, session.Seats.OrderBy(s => s.SeatIndex).ToList());
    }
}
