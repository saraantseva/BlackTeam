using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Options;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.Statuses;
using Microsoft.Extensions.Options;

namespace BlackTeam.BLL.Services.Mapping;

public sealed class GameStateMapper(IOptions<TableTimeoutOptions> timeouts)
{
    private readonly TableTimeoutOptions _timeouts = timeouts.Value;

    public TableStateDto Map(
        TableInfo table,
        GameRound? round,
        Shoe? shoe,
        IReadOnlyDictionary<Guid, string> playerUsernames,
        IReadOnlyList<SeatedPlayerDto>? seatedPlayers = null,
        DateTime? serverUtcNow = null)
    {
        var seated = seatedPlayers ?? Array.Empty<SeatedPlayerDto>();

        if (round is null)
        {
            return new TableStateDto(
                TableId: table.Id,
                TableName: table.Name,
                MinBet: table.Rules.MinBet,
                MaxBet: table.Rules.MaxBet,
                DealerHitsSoft17: table.Rules.DealerHitsSoft17,
                AllowSurrender: table.Rules.AllowSurrender,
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
                PhaseDeadlineUtc: null,
                ServerUtcNow: serverUtcNow);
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
            ? new HandScore([round.DealerCards[0]]).Value
            : round.DealerValue;

        var hands = round.Hands
            .OrderBy(h => h.SeatIndex)
            .ThenBy(h => h.HandIndex)
            .Select(h => MapHand(round, h, playerUsernames))
            .ToList();

        DateTime? phaseDeadlineUtc = round.Status switch
        {
            RoundStatus.Betting => round.PhaseStartedAt.Add(_timeouts.BettingTimeout),
            RoundStatus.PlayerTurn => round.PhaseStartedAt.Add(_timeouts.PlayerTurnTimeout),
            _ => null
        };

        return new TableStateDto(
            TableId: table.Id,
            TableName: table.Name,
            MinBet: round.Rules.MinBet,
            MaxBet: round.Rules.MaxBet,
            DealerHitsSoft17: round.Rules.DealerHitsSoft17,
            AllowSurrender: round.Rules.AllowSurrender,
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
            PhaseDeadlineUtc: phaseDeadlineUtc,
            ServerUtcNow: serverUtcNow);
    }

    private static HandDto MapHand(
        GameRound round,
        Hand hand,
        IReadOnlyDictionary<Guid, string> playerUsernames)
    {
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
            CanSplit: round.CanSplit(hand),
            CanDouble: round.CanDouble(hand),
            CanSurrender: round.CanSurrender(hand),
            Cards: cards,
            Bets: bets);
    }
}