using BlackTeam.BLL.Enums;
using BlackTeam.BLL.States;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Entities;

public sealed class GameRound
{
    public void ForfeitPlayerHands(Guid playerId)
        => Transition(_state.ForfeitPlayerHands(this, playerId));

    private RoundState _state = new WaitingState();

    public Guid Id { get; private set; }
    public Guid TableId { get; private set; }
    public Guid ShoeId { get; private set; }
    public Guid ConfigurationId { get; private set; }
    public int RoundNumber { get; private set; }
    public TableConfiguration Configuration { get; private set; } = default!;
    public RoundStatus Status
    {
        get => _state.Status;
        private set => _state = RoundStateFactory.Create(value);
    }

    public List<Hand> Hands { get; private set; } = new();
    public List<Card> DealerCards { get; private set; } = new();
    public Guid? ActiveHandId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime PhaseStartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public int DealerValue => CalculateCards(DealerCards);
    public bool DealerIsSoft => IsSoftHand(DealerCards);
    public bool DealerIsBlackjack => DealerCards.Count == 2 && DealerValue == 21;
    public bool DealerIsBusted => DealerValue > 21;

    public int PlayerCount => Hands.Select(h => h.PlayerId).Distinct().Count();
    public Hand? ActiveHand => ActiveHandId == null ? null : Hands.FirstOrDefault(h => h.Id == ActiveHandId);

    private GameRound() { }

    public GameRound(Guid tableId, Guid shoeId, int roundNumber, TableConfiguration configuration)
    {
        var now = DateTime.UtcNow;
        Id = Guid.NewGuid();
        TableId = tableId;
        ShoeId = shoeId;
        RoundNumber = roundNumber;
        Configuration = configuration;
        ConfigurationId = configuration.Id;
        StartedAt = now;
        PhaseStartedAt = now;
    }

    public void Start() => Transition(_state.Start(this));
    public void PlaceBet(Guid playerId, int seatIndex, decimal amount) => Transition(_state.PlaceBet(this, playerId, seatIndex, amount));
    public void CloseBetting() => Transition(_state.CloseBetting(this));
    public void DealInitialCards(Func<Card> draw) => Transition(_state.DealInitialCards(this, draw));
    public void Hit(Func<Card> draw) => Transition(_state.Hit(this, draw));
    public void Stand() => Transition(_state.Stand(this));
    public void Split(Func<Card> draw) => Transition(_state.Split(this, draw));
    public void Double(Func<Card> draw) => Transition(_state.Double(this, draw));
    public void Surrender() => Transition(_state.Surrender(this));
    public void PlayDealer(Func<Card> draw) => Transition(_state.PlayDealer(this, draw));
    public void Settle() => Transition(_state.Settle(this));
    public void Cancel() => Transition(_state.Cancel(this));

    private void Transition(RoundState next)
    {
        var previousStatus = _state.Status;
        _state = next;
        if (next.Status != previousStatus)
        {
            PhaseStartedAt = DateTime.UtcNow;
        }
    }

    public void ResetPhaseTimer() => PhaseStartedAt = DateTime.UtcNow;

    public void AddHand(Hand hand) => Hands.Add(hand);
    public int SplitCountFor(Guid playerId) => Hands.Count(h => h.PlayerId == playerId && h.ParentHandId != null);
    public int NextHandIndexFor(Guid playerId) => Hands.Where(h => h.PlayerId == playerId).Max(h => h.HandIndex) + 1;

    public bool TryActivateFirstHand()
    {
        var first = Hands.Where(h => h.Status == HandStatus.Active).OrderBy(h => h.SeatIndex).ThenBy(h => h.HandIndex).FirstOrDefault();
        ActiveHandId = first?.Id;
        if (first != null) PhaseStartedAt = DateTime.UtcNow;
        return first != null;
    }

    public bool TryActivateNextHand()
    {
        var ordered = Hands.Where(h => h.Status == HandStatus.Active).OrderBy(h => h.SeatIndex).ThenBy(h => h.HandIndex).ToList();
        if (ordered.Count == 0) { ActiveHandId = null; return false; }
        var current = ActiveHand;
        var idx = current == null ? -1 : ordered.FindIndex(h => h.Id == current.Id);
        var next = ordered.Skip(idx + 1).FirstOrDefault() ?? ordered.FirstOrDefault();
        ActiveHandId = next?.Id;
        if (ActiveHandId != null) PhaseStartedAt = DateTime.UtcNow;
        return ActiveHandId != null;
    }

    public void MarkCompleted() => CompletedAt = DateTime.UtcNow;

    public static int CalculateCards(IReadOnlyList<Card> cards)
    {
        var sum = cards.Sum(c => c.BaseValue);
        var aces = cards.Count(c => c.IsAce);
        while (sum > 21 && aces > 0) { sum -= 10; aces--; }
        return sum;
    }

    private static bool IsSoftHand(IReadOnlyList<Card> cards)
    {
        var sum = cards.Sum(c => c.BaseValue);
        var aces = cards.Count(c => c.IsAce);
        while (sum > 21 && aces > 0) { sum -= 10; aces--; }
        return aces > 0 && sum <= 21;
    }

    public GameRound Clone() => new()
    {
        Id = Id,
        TableId = TableId,
        ShoeId = ShoeId,
        ConfigurationId = ConfigurationId,
        RoundNumber = RoundNumber,
        Configuration = Configuration,
        _state = RoundStateFactory.Create(Status),
        Hands = Hands.Select(h => h.Clone()).ToList(),
        DealerCards = new List<Card>(DealerCards),
        ActiveHandId = ActiveHandId,
        StartedAt = StartedAt,
        PhaseStartedAt = PhaseStartedAt,
        CompletedAt = CompletedAt
    };
}
