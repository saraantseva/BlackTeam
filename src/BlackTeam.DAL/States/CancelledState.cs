using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.States;

public sealed class CancelledState : RoundState
{
    public override RoundStatus Status => RoundStatus.Cancelled;

    public override RoundState Cancel(GameRound round)
        => throw new InvalidOperationException("Round already cancelled.");
}