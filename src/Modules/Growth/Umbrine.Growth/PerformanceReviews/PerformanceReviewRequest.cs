using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed class PerformanceReviewRequest
{
    public const int NoteLimit = 2000;

    private PerformanceReviewRequest() { }

    internal PerformanceReviewRequest(
        Guid organizationId,
        Guid personId,
        Guid requestedBy,
        string employeeName,
        string? note,
        DateTimeOffset requestedAt
    )
    {
        OrganizationId = organizationId;
        Id = Guid.CreateVersion7(requestedAt);
        PersonId = personId;
        RequestedBy = requestedBy;
        EmployeeName = employeeName;
        Note = note?.Trim() ?? "";
        if (Note.Length > NoteLimit)
            throw new GrowthValidationException("growth.review-request.note-too-long");

        RequestedAt = requestedAt;
    }

    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid RequestedBy { get; private set; }
    public string EmployeeName { get; private set; } = "";
    public string Note { get; private set; } = "";
    public DateTimeOffset RequestedAt { get; private set; }
    public long Version { get; private set; } = 1;
    public PerformanceReviewRequestStatus Status { get; private set; } =
        PerformanceReviewRequestStatus.AwaitingHr;
    public string? DecisionReason { get; private set; }
    public Guid? ReviewId { get; private set; }
    public PerformanceReview? Review { get; private set; }

    internal void AttachPreparation(Guid reviewId)
    {
        RequirePending();
        ReviewId = reviewId;
        Status = PerformanceReviewRequestStatus.InPreparation;
        Version++;
    }

    internal void Withdraw()
    {
        RequirePending();
        Status = PerformanceReviewRequestStatus.Withdrawn;
        Version++;
    }

    internal void Decline(string? reason)
    {
        RequirePending();
        var trimmed = reason?.Trim() ?? "";
        if (trimmed.Length is 0 or > NoteLimit)
            throw new GrowthValidationException("growth.review-request.decline-reason");

        DecisionReason = trimmed;
        Status = PerformanceReviewRequestStatus.Declined;
        Version++;
    }

    private void RequirePending()
    {
        if (Status != PerformanceReviewRequestStatus.AwaitingHr)
            throw new GrowthConflictException();
    }
}
