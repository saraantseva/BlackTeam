using BlackTeam.BLL.Enums;
using BlackTeam.BLL.States;

namespace BlackTeam.BLL.Entities;

public sealed class GameRound
{
    private readonly List<Hand> _hands = new();
    private readonly List<Card> _dealerCards = new();
    private RoundState _state = new WaitingState();

    public Guid Id { get; private set; }
    public Guid TableId { get; private set; }
    public Guid ShoeId { get; private set; }
    public Guid ConfigurationId { get; private set; }
    public int RoundNumber { get; private set; }
    public TableRules Rules { get; private set; } = default!;
    public RoundStatus Status
    {
        get => _state.Status;
        private set => _state = RoundStateFactory.Create(value);
    }

    public IReadOnlyList<Hand> Hands => _hands.AsReadOnly();
    public IReadOnlyList<Card> DealerCards => _dealerCards.AsReadOnly();
    public Guid? ActiveHandId { get; private set; }
    public DateTime PhaseStartedAt { get; private set; }

    public HandScore DealerScore => new(_dealerCards);
    public int DealerValue => DealerScore.Value;
    public bool DealerIsSoft => DealerScore.IsSoft;
    public bool DealerIsBlackjack => DealerScore.IsBlackjack;
    public bool DealerIsBusted => DealerScore.IsBusted;

    public int PlayerCount => _hands.Select(h => h.PlayerId).Distinct().Count();
    public Hand? ActiveHand => ActiveHandId == null ? null : _hands.FirstOrDefault(h => h.Id == ActiveHandId);

    private GameRound() { }

    public GameRound(Guid tableId, Guid shoeId, int roundNumber,
        TableRules rules, DateTime now)
    {
        Id = Guid.NewGuid();
        TableId = tableId;
        ShoeId = shoeId;
        RoundNumber = roundNumber;
        Rules = rules ?? throw new ArgumentNullException(nameof(rules));
        ConfigurationId = rules.Id;
        PhaseStartedAt = now;
    }

    public void Start(DateTime now)
        => Transition(() => _state.Start(this), now);

    public void PlaceBet(Guid playerId, int seatIndex, decimal amount, DateTime now)
        => Transition(() => _state.PlaceBet(this, playerId, seatIndex, amount), now);

    public void WithdrawPlayerBet(Guid playerId, DateTime now)
        => Transition(() => _state.WithdrawPlayerBet(this, playerId), now);

    public void CloseBetting(DateTime now)
        => Transition(() => _state.CloseBetting(this), now);

    public void DealInitialCards(Func<Card> draw, DateTime now)
        => Transition(() => _state.DealInitialCards(this, draw), now);

    public void Hit(Func<Card> draw, DateTime now)
        => Transition(() => _state.Hit(this, draw), now, resetTimerOnSuccess: true);

    public void Stand(DateTime now)
        => Transition(() => _state.Stand(this), now);

    public void Split(Func<Card> draw, DateTime now)
        => Transition(() => _state.Split(this, draw), now, resetTimerOnSuccess: true);

    public void Double(Func<Card> draw, DateTime now)
        => Transition(() => _state.Double(this, draw), now);

    public void Surrender(DateTime now)
        => Transition(() => _state.Surrender(this), now);

    public void PlayDealer(Func<Card> draw, DateTime now)
        => Transition(() => _state.PlayDealer(this, draw), now);

    public void Settle(DateTime now)
        => Transition(() => _state.Settle(this), now);

    public void Cancel(DateTime now)
        => Transition(() => _state.Cancel(this), now);

    public void ForfeitPlayerHands(Guid playerId, DateTime now)
        => Transition(() => _state.ForfeitPlayerHands(this, playerId), now);

    public bool CanSplit(Hand hand) => ValidateSplit(hand) is null;
    public bool CanDouble(Hand hand) => ValidateDouble(hand) is null;
    public bool CanSurrender(Hand hand) => ValidateSurrender(hand) is null;

    internal void EnsureCanSplit(Hand hand)
    {
        if (ValidateSplit(hand) is { } error)
            throw new InvalidOperationException(error);
    }

    internal void EnsureCanDouble(Hand hand)
    {
        if (ValidateDouble(hand) is { } error)
            throw new InvalidOperationException(error);
    }

    internal void EnsureCanSurrender(Hand hand)
    {
        if (ValidateSurrender(hand) is { } error)
            throw new InvalidOperationException(error);
    }

    private string? ValidateSplit(Hand hand)
    {
        if (Status != RoundStatus.PlayerTurn || ActiveHandId != hand.Id)
            return "It is not your turn for this hand.";
        if (!hand.CanSplit)
            return "Split is not allowed.";
        if (!Rules.CanResplit(SplitCountFor(hand.PlayerId)))
            return "Max splits reached.";
        return null;
    }

    private string? ValidateDouble(Hand hand)
    {
        if (Status != RoundStatus.PlayerTurn || ActiveHandId != hand.Id)
            return "It is not your turn for this hand.";
        if (!hand.CanDouble)
            return "Double is not allowed.";
        if (hand.IsSplit && !Rules.AllowDoubleAfterSplit)
            return "Double after split is not allowed.";
        return null;
    }

    private string? ValidateSurrender(Hand hand)
    {
        if (Status != RoundStatus.PlayerTurn || ActiveHandId != hand.Id)
            return "It is not your turn for this hand.";
        if (!Rules.AllowSurrender)
            return "Surrender is not allowed.";
        if (hand.Status != HandStatus.Active || hand.CardCount != 2 || hand.WasActed)
            return "Surrender only as first action.";
        return null;
    }

    private void Transition(Func<RoundState> action, DateTime now, bool resetTimerOnSuccess = false)
    {
        var previousStatus = _state.Status;
        var previousHandId = ActiveHandId;

        _state = action();

        if (resetTimerOnSuccess || _state.Status != previousStatus || ActiveHandId != previousHandId)
        {
            PhaseStartedAt = now;
        }
    }

    internal void AddHand(Hand hand) => _hands.Add(hand);
    internal void RemoveHandsForPlayer(Guid playerId) => _hands.RemoveAll(h => h.PlayerId == playerId);
    internal void AddDealerCard(Card card) => _dealerCards.Add(card);

    public int SplitCountFor(Guid playerId) => _hands.Count(h => h.PlayerId == playerId && h.ParentHandId != null);
    public int NextHandIndexFor(Guid playerId) => _hands.Where(h => h.PlayerId == playerId).Max(h => h.HandIndex) + 1;

    public bool TryActivateFirstHand()
        => TryActivateNextHand();

    public bool TryActivateNextHand()
    {
        var next = _hands
            .Where(h => h.Status == HandStatus.Active)
            .OrderBy(h => h.SeatIndex)
            .ThenBy(h => h.HandIndex)
            .FirstOrDefault();

        ActiveHandId = next?.Id;
        return ActiveHandId is not null;
    }

    public GameRound Clone()
    {
        var copy = new GameRound
        {
            Id = Id,
            TableId = TableId,
            ShoeId = ShoeId,
            ConfigurationId = ConfigurationId,
            RoundNumber = RoundNumber,
            Rules = Rules,
            _state = RoundStateFactory.Create(Status),
            ActiveHandId = ActiveHandId,
            PhaseStartedAt = PhaseStartedAt,
        };
        copy._hands.AddRange(_hands.Select(h => h.Clone()));
        copy._dealerCards.AddRange(_dealerCards);
        return copy;
    }
}