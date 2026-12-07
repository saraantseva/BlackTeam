using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.States;

public sealed class WaitingState : RoundState
{
    public override RoundStatus Status => RoundStatus.Waiting;

    public override RoundState Start(GameRound round) => new BettingState();

    public override RoundState Cancel(GameRound round) => new CancelledState();
}