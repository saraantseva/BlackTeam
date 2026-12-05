using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.Entities;

public sealed class TableSeat
{
    public Guid Id { get; private set; }
    public Guid TableId { get; private set; }
    public Guid PlayerId { get; private set; }
    public int SeatIndex { get; private set; }
    public SeatStatus Status { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public DateTime? DisconnectedAt { get; private set; }

    private TableSeat() { }

    public TableSeat(Guid tableId, Guid playerId, int seatIndex)
    {
        if (seatIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(seatIndex));

        Id = Guid.NewGuid();
        TableId = tableId;
        PlayerId = playerId;
        SeatIndex = seatIndex;
        Status = SeatStatus.Active;
        JoinedAt = DateTime.UtcNow;
    }

    public void MarkActive()
    {
        Status = SeatStatus.Active;
        DisconnectedAt = null;
    }

    public void MarkDisconnected(DateTime utcNow)
    {
        Status = SeatStatus.Disconnected;
        DisconnectedAt ??= utcNow;
    }

    public void MarkSittingOut()
    {
        Status = SeatStatus.SittingOut;
    }

    public TableSeat Clone() => new()
    {
        Id = Id,
        TableId = TableId,
        PlayerId = PlayerId,
        SeatIndex = SeatIndex,
        Status = Status,
        JoinedAt = JoinedAt,
        DisconnectedAt = DisconnectedAt
    };
}
