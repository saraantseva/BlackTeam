using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.States;

public sealed class WaitingState : RoundState
{
    public override RoundStatus Status => RoundStatus.Waiting;

    public override RoundState Start(GameRound round)
    {
        if (round.PlayerCount < 2)
            throw new InvalidOperationException("At least 2 players required to start the round.");

        return new BettingState();
    }
}