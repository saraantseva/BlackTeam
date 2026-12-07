using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Services.Session;
using BlackTeam.DAL.Abstractions.Services;

namespace BlackTeam.BLL.Services.Game;

public sealed class ShoeService(IRandomProvider random)
{
    private const double ReshuffleThreshold = 0.75;

    public Shoe GetOrCreateShoe(TableSession session, TableInfo table)
    {
        if (session.CurrentShoe is null || session.CurrentShoe.NeedsReshuffle(ReshuffleThreshold))
        {
            session.CurrentShoe = table.CreateShoe(random.GenerateSeed());
        }

        return session.CurrentShoe;
    }

    public Card DrawCard(TableSession session, TableInfo table)
    {
        if (session.CurrentShoe is null || session.CurrentShoe.CardsRemaining <= 0)
        {
            session.CurrentShoe = table.CreateShoe(random.GenerateSeed());
        }

        return session.CurrentShoe.Draw();
    }
}