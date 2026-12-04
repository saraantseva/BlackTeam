using BlackTeam.BLL.Abstractions.Services;

namespace BlackTeam.BLL.Services
{
    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}