namespace Umbrine.Access.Persistence;

/// <summary>Writes accepted for one limit subject on one UTC calendar day.</summary>
internal sealed class DailyWriteUsageRow
{
    public DailyWriteKind Kind { get; init; }
    public Guid SubjectId { get; init; }
    public DateOnly Day { get; init; }
    public int Count { get; init; }
}
