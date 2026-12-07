using MediatR;

namespace BlackTeam.BLL.Abstractions.Commands
{
    public interface ITableCommand
    {
        Guid TableId { get; }
    }

}