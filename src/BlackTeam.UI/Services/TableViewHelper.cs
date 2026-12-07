using System.Globalization;
using BlackTeam.Contracts.Dtos;

namespace BlackTeam.UI.Services;

public enum ChipPhase
{
    AtPlayers,
    CollectingToDealer,
    AtDealerPot,
    ReturningToWinners
}

public enum PlayerHandAction
{
    Hit,
    Stand,
    Double,
    Split,
    Surrender
}

public sealed record PositionedSeat(
    Guid PlayerId,
    string Username,
    int SeatIndex,
    string Status,
    IReadOnlyList<HandDto> Hands,
    double LeftPct,
    double TopPct);

public static class TableViewHelper
{
    public static string BuildWinnerBannerText(TableStateDto state)
    {
        var playerNets = state.Hands
            .GroupBy(h => h.PlayerId)
            .Select(g => new
            {
                Username = g.First().PlayerUsername,
                Net = g.Sum(h => h.Bets.Sum(b => b.Payout ?? 0m)) - g.Sum(h => h.Bets.Sum(b => b.Amount))
            })
            .ToList();

        var winners = playerNets.Where(p => p.Net > 0).Select(p => p.Username).ToList();
        if (winners.Count > 0)
            return $"Победа: {string.Join(", ", winners)}";

        var pushes = playerNets.Where(p => p.Net == 0).Select(p => p.Username).ToList();
        if (pushes.Count > 0)
            return $"Ничья: {string.Join(", ", pushes)}";

        return "Выиграл дилер";
    }

    public static List<PositionedSeat> BuildPositionedSeats(TableStateDto state, Guid myPlayerId)
    {
        var handsByPlayer = state.Hands
            .GroupBy(h => h.PlayerId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<HandDto>)g.OrderBy(h => h.HandIndex).ToList());

        var grouped = state.SeatedPlayers
            .Select(seated =>
            {
                handsByPlayer.TryGetValue(seated.PlayerId, out var pHands);
                return new
                {
                    seated.PlayerId,
                    seated.Username,
                    seated.SeatIndex,
                    seated.Status,
                    Hands = pHands ?? Array.Empty<HandDto>()
                };
            })
            .OrderBy(x => x.SeatIndex)
            .ToList();

        if (grouped.Count == 0)
            return [];

        var myIdx = grouped.FindIndex(x => x.PlayerId == myPlayerId);
        var ordered = myIdx >= 0
            ? grouped.Skip(myIdx).Concat(grouped.Take(myIdx)).ToList()
            : grouped;

        var result = new List<PositionedSeat>(ordered.Count);

        var first = ordered[0];
        if (myIdx >= 0)
        {
            result.Add(new PositionedSeat(first.PlayerId, first.Username, first.SeatIndex, first.Status, first.Hands, 50.0, 84.0));
        }

        var others = myIdx >= 0 ? ordered.Skip(1).ToList() : ordered;
        if (others.Count == 0)
            return result;

        if (others.Count == 1)
        {
            var (x, y) = OvalPoint(165.0);
            var o = others[0];
            result.Add(new PositionedSeat(o.PlayerId, o.Username, o.SeatIndex, o.Status, o.Hands, x, y));
            return result;
        }

        var leftCount = (others.Count + 1) / 2;
        var rightCount = others.Count / 2;

        for (int i = 0; i < others.Count; i++)
        {
            var o = others[i];
            bool isLeft = i % 2 == 0;
            int sideIndex = i / 2;
            int sideTotal = isLeft ? leftCount : rightCount;

            double t = sideTotal == 1 ? 0.5 : (double)sideIndex / (sideTotal - 1);
            double angleDeg = isLeft
                ? 142.0 + t * (198.0 - 142.0)
                : 38.0 - t * (38.0 - (-18.0));

            var (x, y) = OvalPoint(angleDeg);
            result.Add(new PositionedSeat(o.PlayerId, o.Username, o.SeatIndex, o.Status, o.Hands, x, y));
        }

        return result;
    }

    public static string BuildDealerVectorStyle(double leftPct, double topPct)
    {
        var dxToDealer = (50.0 - leftPct) * 5.5;
        var dyToDealer = (24.0 - topPct) * 4.5;
        return $"--dealer-dx: {dxToDealer.ToString("0.##", CultureInfo.InvariantCulture)}px; --dealer-dy: {dyToDealer.ToString("0.##", CultureInfo.InvariantCulture)}px;";
    }

    public static List<string> DecomposeChips(decimal amount)
    {
        var result = new List<string>();
        var remaining = (int)Math.Floor(amount);

        (int Value, string Css)[] denoms =
        [
            (500, "chip-500"),
            (100, "chip-100"),
            (25,  "chip-25"),
            (10,  "chip-10"),
            (5,   "chip-5"),
            (1,   "chip-1")
        ];

        foreach (var (val, css) in denoms)
        {
            while (remaining >= val && result.Count < 10)
            {
                result.Add(css);
                remaining -= val;
            }
        }

        if (result.Count == 0 && amount > 0)
            result.Add("chip-1");

        return result;
    }

    private static (double LeftPct, double TopPct) OvalPoint(double angleDeg)
    {
        const double rx = 44.0;
        const double ry = 36.0;
        var rad = angleDeg * Math.PI / 180.0;
        return (50.0 + rx * Math.Cos(rad), 50.0 + ry * Math.Sin(rad));
    }
}