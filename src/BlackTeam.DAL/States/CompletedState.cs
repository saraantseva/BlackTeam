using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.States;

public sealed class CompletedState : RoundState
{
    public override RoundStatus Status => RoundStatus.Completed;

    public override RoundState Cancel(GameRound round)
        => throw new InvalidOperationException("Round already completed.");
}
