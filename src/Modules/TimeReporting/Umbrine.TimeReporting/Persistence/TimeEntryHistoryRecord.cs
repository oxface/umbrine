using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting.Persistence;

internal sealed class TimeEntryHistoryRecord
{
    private TimeEntryHistoryRecord() { }

    public Guid OrganizationId { get; private init; }
    public Guid EntryId { get; private init; }
    public int Position { get; private init; }
    public WorkEntryAction Action { get; private init; }
    public WorkEntryDetails Details { get; private init; } = null!;
    public Guid ActorUserId { get; private init; }
    public DateTimeOffset ActedAt { get; private init; }
    public string? ReturnReason { get; private init; }
    public string? Clarification { get; private init; }
    public string? WorkNote { get; private init; }

    internal static TimeEntryHistoryRecord Create(
        Guid organizationId,
        Guid entryId,
        int position,
        WorkEntryHistory history
    ) =>
        new()
        {
            OrganizationId = organizationId,
            EntryId = entryId,
            Position = position,
            Action = history.Action,
            Details = history.Details,
            ActorUserId = history.Actor.UserId,
            ActedAt = history.Actor.ActedAt,
            ReturnReason = history.ReturnReason,
            Clarification = history.Clarification,
            WorkNote = history.WorkNote,
        };

    internal WorkEntryHistory Restore() =>
        new(
            Action,
            Details,
            new ReportingActor(ActorUserId, ActedAt),
            ReturnReason,
            Clarification,
            WorkNote
        );
}
