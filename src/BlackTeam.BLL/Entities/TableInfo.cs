namespace BlackTeam.BLL.Entities;

public sealed record TableInfo
{
    public Guid Id { get; }
    public string Name { get; }
    public bool IsActive { get; }
    public TableRules Rules { get; }

    public TableInfo(Guid id, string name, bool isActive, TableRules rules)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Table id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Table name required.", nameof(name));

        Id = id;
        Name = name.Trim();
        IsActive = isActive;
        Rules = rules ?? throw new ArgumentNullException(nameof(rules));
    }

    public void EnsureActive()
    {
        if (!IsActive)
            throw new InvalidOperationException("Table is not active.");
    }

    public Shoe CreateShoe(int seed) => new(Id, Rules.DeckCount, seed);
}