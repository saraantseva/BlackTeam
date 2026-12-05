using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.Contracts;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.Statuses;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Services.Mapping;

public sealed class GameStateMapper
{
    public TableStateDto Map(
        GameTable table,
        GameRound? round,
        Shoe? shoe,
        IReadOnlyDictionary<Guid, string> playerUsernames,
        IReadOnlyList<SeatedPlayerDto>? seatedPlayers = null)
    {
        var seated = seatedPlayers ?? Array.Empty<SeatedPlayerDto>();

        if (round is null)
        {
            return new TableStateDto(
                TableId: table.Id,
                TableName: table.Name,
                MinBet: table.Configuration.MinBet,
                MaxBet: table.Configuration.MaxBet,
                DealerHitsSoft17: table.Configuration.DealerHitsSoft17,
                AllowSurrender: table.Configuration.AllowSurrender,
                RoundId: null,
                RoundNumber: 0,
                Status: RoundStatuses.Waiting,
                ActiveHandId: null,
                DealerCards: Array.Empty<CardDto>(),
                DealerValue: 0,
                DealerIsBusted: false,
                DealerIsBlackjack: false,
                Hands: Array.Empty<HandDto>(),
                ShoeCardsRemaining: shoe?.CardsRemaining ?? 0,
                ShoeTotalCards: shoe?.TotalCards ?? 0,
                SeatedPlayers: seated,
                PhaseDeadlineUtc: null);
        }

        var hideHoleCard = round.Status is RoundStatus.Dealing or RoundStatus.PlayerTurn;

        var dealerCards = new List<CardDto>(round.DealerCards.Count);
        for (int i = 0; i < round.DealerCards.Count; i++)
        {
            if (hideHoleCard && i > 0)
            {
                dealerCards.Add(new CardDto(Suit: null, Rank: null, BaseValue: 0, IsHidden: true));
            }
            else
            {
                var c = round.DealerCards[i];
                dealerCards.Add(new CardDto(c.Suit.ToString(), c.Rank.ToString(), c.BaseValue, IsHidden: false));
            }
        }

        var dealerValue = hideHoleCard && round.DealerCards.Count > 0
            ? GameRound.CalculateCards([round.DealerCards[0]])
            : round.DealerValue;

        var hands = round.Hands
            .OrderBy(h => h.SeatIndex)
            .ThenBy(h => h.HandIndex)
            .Select(h => MapHand(round, h, playerUsernames))
            .ToList();

        DateTime? phaseDeadlineUtc = round.Status switch
        {
            RoundStatus.Betting => round.PhaseStartedAt.Add(SessionTimeouts.BettingTimeout),
            RoundStatus.PlayerTurn => round.PhaseStartedAt.Add(SessionTimeouts.PlayerTurnTimeout),
            _ => null
        };

        return new TableStateDto(
            TableId: table.Id,
            TableName: table.Name,
            MinBet: round.Configuration.MinBet,
            MaxBet: round.Configuration.MaxBet,
            DealerHitsSoft17: round.Configuration.DealerHitsSoft17,
            AllowSurrender: round.Configuration.AllowSurrender,
            RoundId: round.Id,
            RoundNumber: round.RoundNumber,
            Status: round.Status.ToString(),
            ActiveHandId: round.ActiveHandId,
            DealerCards: dealerCards,
            DealerValue: dealerValue,
            DealerIsBusted: !hideHoleCard && round.DealerIsBusted,
            DealerIsBlackjack: !hideHoleCard && round.DealerIsBlackjack,
            Hands: hands,
            ShoeCardsRemaining: shoe?.CardsRemaining ?? 0,
            ShoeTotalCards: shoe?.TotalCards ?? 0,
            SeatedPlayers: seated,
            PhaseDeadlineUtc: phaseDeadlineUtc);
    }

    private static HandDto MapHand(
        GameRound round,
        Hand hand,
        IReadOnlyDictionary<Guid, string> playerUsernames)
    {
        var isActiveTurn = round.Status == RoundStatus.PlayerTurn && round.ActiveHandId == hand.Id;

        var canSplit = isActiveTurn
            && hand.CanSplit
            && round.SplitCountFor(hand.PlayerId) < round.Configuration.MaxSplits;

        var canDouble = isActiveTurn
            && hand.CanDouble
            && (hand.ParentHandId is null || round.Configuration.AllowDoubleAfterSplit);

        var canSurrender = isActiveTurn
            && round.Configuration.AllowSurrender
            && hand.CardCount == 2
            && !hand.WasActed;

        var cards = hand.Cards
            .Select(c => new CardDto(c.Suit.ToString(), c.Rank.ToString(), c.BaseValue, IsHidden: false))
            .ToList();

        var bets = hand.Bets
            .Select(b => new BetDto(b.Id, b.Type.ToString(), b.Status.ToString(), b.Amount, b.Payout))
            .ToList();

        var username = playerUsernames.TryGetValue(hand.PlayerId, out var name) ? name : "Player";

        return new HandDto(
            Id: hand.Id,
            PlayerId: hand.PlayerId,
            PlayerUsername: username,
            SeatIndex: hand.SeatIndex,
            HandIndex: hand.HandIndex,
            ParentHandId: hand.ParentHandId,
            Status: hand.Status.ToString(),
            Value: hand.Value,
            IsSoft: hand.IsSoft,
            IsBlackjack: hand.IsBlackjack,
            IsBusted: hand.IsBusted,
            IsDoubled: hand.IsDoubled,
            CanSplit: canSplit,
            CanDouble: canDouble,
            CanSurrender: canSurrender,
            Cards: cards,
            Bets: bets);
    }
}
