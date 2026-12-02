namespace BlackTeam.DAL.Entities;

public sealed class GameTable
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public Guid ConfigurationId { get; private set; }
    public TableConfiguration Configuration { get; private set; } = default!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private GameTable() { }

    public GameTable(string name, TableConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Table name required.", nameof(name));
        ArgumentNullException.ThrowIfNull(configuration);

        Id = Guid.NewGuid();
        Name = name.Trim();
        Configuration = configuration;
        ConfigurationId = configuration.Id;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }
}