using MediatR;

namespace BlackTeam.BLL.Abstractions.Commands
{
    public interface ITableCommand
    {
        Guid TableId { get; }
    }

    public interface ITableRoundCommand : ITableCommand, IRequest
    {
        Guid RoundId { get; }
    }
    public interface IPlayerTurnCommand : ITableRoundCommand
    {
        Guid PlayerId { get; }
        Guid HandId { get; }
    }
}