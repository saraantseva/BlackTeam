using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.States;

public sealed class CompletedState : RoundState
{
    public override RoundStatus Status => RoundStatus.Completed;

    public override RoundState Cancel(GameRound round)
        => throw new InvalidOperationException("Round already completed.");
}
