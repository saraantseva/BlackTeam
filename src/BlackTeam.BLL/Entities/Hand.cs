using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.Entities;

public sealed class Hand
{
    private readonly List<Card> _cards = new();
    private readonly List<Bet> _bets = new();

    public Guid Id { get; private set; }
    public Guid RoundId { get; private set; }
    public Guid PlayerId { get; private set; }
    public int SeatIndex { get; private set; }
    public int HandIndex { get; private set; }
    public Guid? ParentHandId { get; private set; }
    public HandStatus Status { get; private set; }
    public bool IsDoubled { get; private set; }
    public bool IsSplit { get; private set; }

    public IReadOnlyCollection<Card> Cards => _cards.AsReadOnly();
    public IReadOnlyCollection<Bet> Bets => _bets.AsReadOnly();
    public int CardCount => _cards.Count;
    public HandScore Score => new(_cards);
    public int Value => Score.Value;
    public bool IsSoft => Score.IsSoft;
    public bool IsBlackjack => !IsSplit && ParentHandId is null && Score.IsBlackjack;
    public bool IsBusted => Status == HandStatus.Busted || Score.IsBusted;

    public bool IsTerminal => Status is not HandStatus.Active;
    public bool WasActed => _cards.Count > 2 || IsDoubled || IsSplit;
    public bool CanSplit => _cards.Count == 2 && _cards[0].Rank == _cards[1].Rank && Status == HandStatus.Active;
    public bool CanDouble => _cards.Count == 2 && Status == HandStatus.Active;

    private Hand() { }

    public Hand(Guid roundId, Guid playerId, int seatIndex, int handIndex, Guid? parentHandId = null, bool isSplit = false)
    {
        Id = Guid.NewGuid();
        RoundId = roundId;
        PlayerId = playerId;
        SeatIndex = seatIndex;
        HandIndex = handIndex;
        ParentHandId = parentHandId;
        IsSplit = isSplit || parentHandId is not null;
        Status = HandStatus.Active;
    }

    public void AddCard(Card card) => _cards.Add(card);

    public void AddBet(Bet bet) => _bets.Add(bet);

    public void EvaluateInitial()
    {
        if (IsBlackjack) MarkBlackjack();
    }

    public Hand Split(int newHandIndex)
    {
        if (!CanSplit)
            throw new InvalidOperationException("Split is not allowed.");

        var splitCard = _cards[1];
        _cards.RemoveAt(1);
        IsSplit = true;

        var newHand = new Hand(RoundId, PlayerId, SeatIndex, newHandIndex, parentHandId: Id, isSplit: true);
        newHand.AddCard(splitCard);

        var mainBet = _bets.First(b => b.Type == BetType.Main);
        newHand.AddBet(new Bet(newHand.Id, PlayerId, BetType.Main, mainBet.Amount));

        return newHand;
    }

    public void DoubleMainBet()
    {
        var main = _bets.First(b => b.Type == BetType.Main);
        var doubled = new Bet(Id, PlayerId, BetType.Main, main.Amount);
        _bets.Add(doubled);
        IsDoubled = true;
    }

    public void MarkStood() => Status = HandStatus.Stood;
    public void MarkBusted() => Status = HandStatus.Busted;
    public void MarkBlackjack() => Status = HandStatus.Blackjack;
    public void MarkSurrendered() => Status = HandStatus.Surrendered;
    public void MarkSettled() => Status = HandStatus.Settled;

    public Hand Clone()
    {
        var copy = new Hand
        {
            Id = Id,
            RoundId = RoundId,
            PlayerId = PlayerId,
            SeatIndex = SeatIndex,
            HandIndex = HandIndex,
            ParentHandId = ParentHandId,
            Status = Status,
            IsDoubled = IsDoubled,
            IsSplit = IsSplit
        };
        copy._cards.AddRange(_cards);
        copy._bets.AddRange(_bets.Select(b => b.Clone()));
        return copy;
    }
}