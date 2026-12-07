namespace BlackTeam.DAL.Entities;

public sealed class TableConfiguration
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DeckCount { get; set; }
    public decimal MinBet { get; set; }
    public decimal MaxBet { get; set; }
    public decimal BlackjackPayout { get; set; }
    public decimal InsurancePayout { get; set; }
    public bool DealerHitsSoft17 { get; set; }
    public bool AllowSurrender { get; set; }
    public bool AllowDoubleAfterSplit { get; set; }
    public int MaxSplits { get; set; }
}