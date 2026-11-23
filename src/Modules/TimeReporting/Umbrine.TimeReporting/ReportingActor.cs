namespace Umbrine.TimeReporting;

internal sealed record ReportingActor
{
    public ReportingActor(Guid userId, DateTimeOffset actedAt)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);

        UserId = userId;
        ActedAt = actedAt;
    }

    public Guid UserId { get; }
    public DateTimeOffset ActedAt { get; }
}
