namespace BlackTeam.DAL.Entities;

public sealed class Dealer
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    private Dealer() { }

    public Dealer(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Dealer name required.", nameof(name));

        Id = Guid.NewGuid();
        Name = name.Trim();
    }
}
