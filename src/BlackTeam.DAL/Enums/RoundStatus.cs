namespace BlackTeam.DAL.Enums;

public enum RoundStatus
{
    Waiting = 0,
    Betting = 1,
    Dealing = 2,
    PlayerTurn = 3,
    DealerTurn = 4,
    Settling = 5,
    Completed = 6,
    Cancelled = 7
}