namespace BlackTeam.BLL.Abstractions.Services
{
    public interface ICurrentUser
    {
        Guid? PlayerId { get; }
        string? ConnectionId { get; }
    }
}