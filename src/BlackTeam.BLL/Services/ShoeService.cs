using BlackTeam.DAL.Abstractions.Services;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Entities2;

namespace BlackTeam.BLL.Services;

public sealed class ShoeService(IRandomProvider random)
{
    private const double ReshuffleThreshold = 0.75;

    public Shoe GetOrCreateShoe(TableSession session, GameTable table)
    {
        if (session.CurrentShoe is null || session.CurrentShoe.NeedsReshuffle(ReshuffleThreshold))
        {
            session.CurrentShoe = new Shoe(table.Id, table.Configuration.DeckCount, random.GenerateSeed());
        }

        return session.CurrentShoe;
    }
}
