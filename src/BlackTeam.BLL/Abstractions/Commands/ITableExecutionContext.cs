using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Services.Session;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Abstractions.Commands
{
    public interface ITableExecutionContext
    {
        GameTable Table { get; }
        TableSession Session { get; }
        GameRound Round { get; }
        Shoe Shoe { get; }
        DateTime UtcNow { get; }
        void SuppressBroadcast();
    }
}