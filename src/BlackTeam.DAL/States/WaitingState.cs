using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.States;

public sealed class WaitingState : RoundState
{
    public override RoundStatus Status => RoundStatus.Waiting;

    public override RoundState Start(GameRound round) => new BettingState();
}