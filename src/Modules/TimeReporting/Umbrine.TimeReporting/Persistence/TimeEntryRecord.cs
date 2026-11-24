using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class TimeEntryRecord
{
    private TimeEntryRecord() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public Guid PersonId { get; private init; }
    public string PersonName { get; private init; } = null!;
    public Guid? ReallocationId { get; private init; }
    public DateOnly MonthStart { get; private init; }
    public WorkEntryDetails Details { get; private set; } = null!;
    public WorkEntryStatus Status { get; private set; }
    public Guid? ConfirmedByUserId { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public long Version { get; private set; } = 1;

    private readonly List<TimeEntryHistoryRecord> _history = [];
    internal IReadOnlyList<TimeEntryHistoryRecord> History => _history.AsReadOnly();

    internal static TimeEntryRecord Create(
        Guid organizationId,
        Guid personId,
        string personName,
        ReportingMonth month,
        WorkEntry entry,
        Guid? reallocationId = null
    )
    {
        var record = new TimeEntryRecord
        {
            OrganizationId = organizationId,
            Id = entry.Id,
            PersonId = personId,
            PersonName = personName,
            MonthStart = month.FirstDate,
            ReallocationId = reallocationId,
            Details = entry.Details,
            Status = entry.Status,
        };
        record.AppendHistory(entry);

        return record;
    }

    internal WorkEntry Restore() =>
        WorkEntry.Restore(
            Id,
            Details,
            Status,
            ConfirmedByUserId is { } userId && ConfirmedAt is { } confirmedAt
                ? new ReportingActor(userId, confirmedAt)
                : null,
            _history.OrderBy(item => item.Position).Select(item => item.Restore()).ToArray()
        );

    internal void Apply(WorkEntry entry)
    {
        if (entry.History.Count == _history.Count)
            return;

        Details = entry.Details;
        Status = entry.Status;
        ConfirmedByUserId = entry.ProvisionalConfirmation?.UserId;
        ConfirmedAt = entry.ProvisionalConfirmation?.ActedAt;
        Version++;
        AppendHistory(entry);
    }

    internal void EnsureVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new TimeEntryConflictException();
    }

    private void AppendHistory(WorkEntry entry)
    {
        foreach (var item in entry.History.Skip(_history.Count))
            _history.Add(TimeEntryHistoryRecord.Create(OrganizationId, Id, _history.Count, item));
    }
}
