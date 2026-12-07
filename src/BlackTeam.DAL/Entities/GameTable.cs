namespace BlackTeam.DAL.Entities;

public sealed class GameTable
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid ConfigurationId { get; set; }
    public TableConfiguration Configuration { get; set; } = default!;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}