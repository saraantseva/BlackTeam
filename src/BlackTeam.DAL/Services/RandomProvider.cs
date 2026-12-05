using BlackTeam.DAL.Abstractions.Services;

namespace BlackTeam.DAL.Services;

internal sealed class RandomProvider : IRandomProvider
{
    public int GenerateSeed()
    {
        return Random.Shared.Next(int.MinValue, int.MaxValue);
    }
}