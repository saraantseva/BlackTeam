namespace BlackTeam.BLL.Abstractions.Services;

public interface IClock
{
    DateTime UtcNow { get; }
}
