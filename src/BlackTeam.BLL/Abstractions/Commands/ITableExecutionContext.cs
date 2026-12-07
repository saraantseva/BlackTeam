using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Services.Session;

namespace BlackTeam.BLL.Abstractions.Commands;

public interface ITableExecutionContext
{
    TableInfo Table { get; }
    TableSession Session { get; }
    GameRound Round { get; }
    Shoe Shoe { get; }
    DateTime UtcNow { get; }
    Card DrawCard();
}