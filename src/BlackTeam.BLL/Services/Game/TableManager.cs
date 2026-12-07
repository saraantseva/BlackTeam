using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Session;

namespace BlackTeam.BLL.Services.Game;

public sealed record JoinSeatResult(
    TableSession Session,
    bool AddedNewSeat,
    SeatStatus PreviousStatus,
    DateTime? PreviousDisconnectedAt);

public sealed class TableManager(ITableSessionStore sessionStore)
{
    public const int MaxSeats = 7;

    public IReadOnlyList<TableSeat> GetSeats(Guid tableId)
        => sessionStore.Get(tableId)?.GetSeatsSnapshot() ?? [];

    public LobbySessionSummary GetLobbySummary(Guid tableId)
        => sessionStore.Get(tableId)?.GetLobbySummary() ?? new LobbySessionSummary(0, null);

    public TableSession Join(Guid tableId, Guid playerId)
        => JoinWithResult(tableId, playerId).Session;

    public JoinSeatResult JoinWithResult(Guid tableId, Guid playerId)
    {
        var session = sessionStore.GetOrCreate(tableId);
        var addedNew = false;
        var prevStatus = SeatStatus.Active;
        DateTime? prevDisconnectedAt = null;

        session.MutateSeats(seats =>
        {
            var existing = seats.FirstOrDefault(s => s.PlayerId == playerId);
            if (existing is not null)
            {
                prevStatus = existing.Status;
                prevDisconnectedAt = existing.DisconnectedAt;
                existing.MarkActive();
                return;
            }

            var taken = seats.Select(s => s.SeatIndex).ToHashSet();
            var freeIndex = Enumerable.Range(0, MaxSeats).FirstOrDefault(i => !taken.Contains(i), -1);
            if (freeIndex < 0)
                throw new InvalidOperationException("Table is full.");

            seats.Add(new TableSeat(tableId, playerId, freeIndex));
            addedNew = true;
        });

        return new JoinSeatResult(session, addedNew, prevStatus, prevDisconnectedAt);
    }

    public void RollbackJoin(Guid tableId, Guid playerId, JoinSeatResult joinResult)
    {
        var session = sessionStore.Get(tableId);
        if (session is null)
            return;

        var shouldRemoveSession = false;
        session.MutateSeats(seats =>
        {
            var seat = seats.FirstOrDefault(s => s.PlayerId == playerId);
            if (seat is null)
                return;

            if (joinResult.AddedNewSeat)
            {
                seats.Remove(seat);
                if (seats.Count == 0 && session.CurrentRound is null)
                    shouldRemoveSession = true;
            }
            else if (joinResult.PreviousStatus == SeatStatus.Disconnected)
            {
                seat.MarkDisconnected(joinResult.PreviousDisconnectedAt ?? DateTime.UtcNow);
            }
        });

        if (shouldRemoveSession)
            sessionStore.Remove(tableId);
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
}