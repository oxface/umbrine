namespace Umbrine.Access.Persistence;

internal sealed class WorkflowNoticeReceiptRow
{
    public Guid OrganizationId { get; init; }
    public Guid UserId { get; init; }
    public string Kind { get; init; } = null!;
    public Guid SubjectId { get; init; }
    public long Occurrence { get; init; }
    public DateTimeOffset? ReadAt { get; init; }
    public DateTimeOffset? EmailedAt { get; init; }
    public Guid? LeaseId { get; init; }
    public DateTimeOffset? LeaseUntil { get; init; }
}
