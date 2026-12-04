using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.States;

public static class RoundStateFactory
{
    public static RoundState Create(RoundStatus status) => status switch
    {
        RoundStatus.Waiting => new WaitingState(),
        RoundStatus.Betting => new BettingState(),
        RoundStatus.Dealing => new DealingState(),
        RoundStatus.PlayerTurn => new PlayerTurnState(),
        RoundStatus.DealerTurn => new DealerTurnState(),
        RoundStatus.Settling => new SettlingState(),
        RoundStatus.Completed => new CompletedState(),
        RoundStatus.Cancelled => new CancelledState(),
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown round status.")
    };
}