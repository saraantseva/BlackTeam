using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Entities;

namespace BlackTeam.BLL.Services.Session;

internal sealed class TableExecutionContext : ITableExecutionContext
{
    private TableInfo? _table;
    private TableSession? _session;
    private GameRound? _round;
    private Shoe? _shoe;
    private Func<Card>? _drawCard;
    public DateTime UtcNow { get; private set; }

    public TableInfo Table => _table ?? throw new InvalidOperationException("Table context is not initialized.");
    public TableSession Session => _session ?? throw new InvalidOperationException("Session context is not initialized.");
    public GameRound Round => _round ?? throw new InvalidOperationException("Round context is not initialized.");
    public Shoe Shoe => _session?.CurrentShoe ?? _shoe ?? throw new InvalidOperationException("Shoe context is not initialized.");

    public bool ShouldBroadcast { get; private set; } = true;

    public void Initialize(TableInfo table, TableSession session,
        GameRound round, Shoe shoe, Func<Card> drawCard, DateTime now)
    {
        _table = table;
        _session = session;
        _round = round;
        _shoe = shoe;
        _drawCard = drawCard;
        UtcNow = now;
        ShouldBroadcast = true;
    }

    public Card DrawCard()
        => (_drawCard ?? throw new InvalidOperationException("Draw card delegate is not initialized."))();

}