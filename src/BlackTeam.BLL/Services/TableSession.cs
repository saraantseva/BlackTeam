using BlackTeam.DAL.Entities2;

namespace BlackTeam.BLL.Services;

public sealed class TableSession(Guid tableId)
{
    public Guid TableId { get; } = tableId;
    public List<TableSeat> Seats { get; } = new();
    public GameRound? CurrentRound { get; set; }
    public Shoe? CurrentShoe { get; set; }
    public int LastRoundNumber { get; set; }
    public List<GameRound> CompletedRounds { get; } = new();
}
