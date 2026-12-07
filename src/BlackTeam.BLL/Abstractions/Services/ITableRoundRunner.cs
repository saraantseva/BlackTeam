using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Services.Session;

namespace BlackTeam.BLL.Abstractions.Services;

public sealed record PlayerTurnContext(
    GameRound Round,
    Func<Card> DrawCard,
    DateTime UtcNow);

public sealed record TableRoundContext(
    TableInfo Table,
    TableSession Session,
    GameRound Round,
    Func<Card> DrawCard,
    DateTime UtcNow);

public interface ITableRoundRunner
{
    Task ExecuteRoundActionAsync(
        Guid tableId,
        Guid roundId,
        Func<TableRoundContext, CancellationToken, Task> action,
        CancellationToken ct = default);

    Task ExecutePlayerTurnAsync(
        Guid tableId,
        Guid roundId,
        Guid playerId,
        Guid handId,
        Func<PlayerTurnContext, CancellationToken, Task> action,
        CancellationToken ct = default);
}