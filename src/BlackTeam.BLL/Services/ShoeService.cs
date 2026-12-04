using BlackTeam.BLL.Abstractions;
using BlackTeam.DAL.Abstractions.Services;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Services;

public sealed class ShoeService
{
    private const double ReshuffleThreshold = 0.75;
    private readonly IUnitOfWork _uow;
    private readonly IRandomProvider _random;

    public ShoeService(IUnitOfWork uow, IRandomProvider random)
    {
        _uow = uow;
        _random = random;
    }

    public async Task<Shoe> GetOrCreateShoeAsync(GameTable table, CancellationToken ct = default)
    {
        var shoe = await _uow.Shoes.FirstOrDefaultAsync(new LatestShoeByTableSpec(table.Id), ct);

        if (shoe is null || shoe.NeedsReshuffle(ReshuffleThreshold))
        {
            shoe = new Shoe(table.Id, table.Configuration.DeckCount, _random.GenerateSeed());
            await _uow.Shoes.AddAsync(shoe, ct);
        }

        return shoe;
    }
}