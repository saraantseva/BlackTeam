using BlackTeam.BLL.Enums;
using BlackTeam.BLL.States;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Entities;

public sealed class GameRound
{
    public void ForfeitPlayerHands(Guid playerId, DateTime now)
        => Transition(_state.ForfeitPlayerHands(this, playerId), now);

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
    public DateTime PhaseStartedAt { get; private set; }

    public int DealerValue => CalculateCards(DealerCards);
    public bool DealerIsSoft => IsSoftHand(DealerCards);
    public bool DealerIsBlackjack => DealerCards.Count == 2 && DealerValue == 21;
    public bool DealerIsBusted => DealerValue > 21;

    public int PlayerCount => Hands.Select(h => h.PlayerId).Distinct().Count();
    public Hand? ActiveHand => ActiveHandId == null ? null : Hands.FirstOrDefault(h => h.Id == ActiveHandId);

    private GameRound() { }

    public GameRound(Guid tableId, Guid shoeId, int roundNumber, 
        TableConfiguration configuration, DateTime now)
    {
        Id = Guid.NewGuid();
        TableId = tableId;
        ShoeId = shoeId;
        RoundNumber = roundNumber;
        Configuration = configuration;
        ConfigurationId = configuration.Id;
        PhaseStartedAt = now;
    }

    public void Start(DateTime now) 
        => Transition(_state.Start(this), now);
    public void PlaceBet(Guid playerId, int seatIndex, 
        decimal amount, DateTime now) 
        => Transition(_state.PlaceBet(this, playerId, seatIndex, amount), now);
    public void CloseBetting(DateTime now) 
        => Transition(_state.CloseBetting(this), now);
    public void DealInitialCards(Func<Card> draw, DateTime now)
        => Transition(_state.DealInitialCards(this, draw), now);
    public void Hit(Func<Card> draw, DateTime now) 
        => Transition(_state.Hit(this, draw), now);
    public void Stand(DateTime now) 
        => Transition(_state.Stand(this), now);
    public void Split(Func<Card> draw, DateTime now) 
        => Transition(_state.Split(this, draw), now);
    public void Double(Func<Card> draw, DateTime now) 
        => Transition(_state.Double(this, draw), now  );
    public void Surrender(DateTime now) 
        => Transition(_state.Surrender(this), now);
    public void PlayDealer(Func<Card> draw, DateTime now) 
        => Transition(_state.PlayDealer(this, draw), now);
    public void Settle(DateTime now) 
        => Transition(_state.Settle(this), now);
    public void Cancel(DateTime now) 
        => Transition(_state.Cancel(this), now);


    private void Transition(RoundState next, DateTime now)
    {
        var previousStatus = _state.Status;
        var previousHandId = ActiveHandId;

        _state = next;

        if (next.Status != previousStatus || ActiveHandId != previousHandId)
        {
            PhaseStartedAt = now;
        }
    }

    public void AddHand(Hand hand) => Hands.Add(hand);
    public int SplitCountFor(Guid playerId) => Hands.Count(h => h.PlayerId == playerId && h.ParentHandId != null);
    public int NextHandIndexFor(Guid playerId) => Hands.Where(h => h.PlayerId == playerId).Max(h => h.HandIndex) + 1;

    public bool TryActivateFirstHand()
    {
        var first = Hands.Where(h => h.Status == HandStatus.Active).OrderBy(h => h.SeatIndex).ThenBy(h => h.HandIndex).FirstOrDefault();
        ActiveHandId = first?.Id;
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
        return ActiveHandId != null;
    }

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
        DealerCards = [.. DealerCards],
        ActiveHandId = ActiveHandId,
        PhaseStartedAt = PhaseStartedAt,
    };
}
