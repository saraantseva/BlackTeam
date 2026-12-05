using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.States;

public sealed class CancelledState : RoundState
{
    public override RoundStatus Status => RoundStatus.Cancelled;

    public override RoundState Cancel(GameRound round)
        => throw new InvalidOperationException("Round already cancelled.");
}