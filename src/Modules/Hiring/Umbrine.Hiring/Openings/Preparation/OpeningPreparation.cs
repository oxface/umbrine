using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings.Preparation;

internal sealed class OpeningPreparation
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningId { get; private set; }
    public long Version { get; private set; }
    public Guid? CoordinatorPersonId { get; private set; }
    public Guid? ReviewerPersonId { get; private set; }
    public DateTimeOffset? CoordinatorAssignedAt { get; private set; }
    public DateTimeOffset? ReviewerAssignedAt { get; private set; }
    public Guid? ReviewedByPersonId { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public string ReviewedByName { get; private set; } = "";
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewedFingerprint { get; private set; }
    public string ReviewComment { get; private set; } = "";

    internal static OpeningPreparation Create(Guid organizationId, Guid openingId) =>
        new() { OrganizationId = organizationId, OpeningId = openingId };

    internal void EnsureVersionMatches(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new HiringConflictException();
    }

    internal void AssignTeam(SaveOpeningTeam request, DateTimeOffset now)
    {
        EnsureVersionMatches(request.ExpectedVersion);
        if (request.CoordinatorPersonId == Guid.Empty || request.ReviewerPersonId == Guid.Empty)
            throw new HiringValidationException("hiring.preparation.person-unavailable");
        if (CoordinatorPersonId != request.CoordinatorPersonId)
            CoordinatorAssignedAt = request.CoordinatorPersonId.HasValue ? now : null;

        if (ReviewerPersonId != request.ReviewerPersonId)
            ReviewerAssignedAt = request.ReviewerPersonId.HasValue ? now : null;

        CoordinatorPersonId = request.CoordinatorPersonId;
        ReviewerPersonId = request.ReviewerPersonId;
        Version++;
    }

    internal void RecordReview(
        Guid reviewerPersonId,
        Guid userId,
        string reviewerName,
        string fingerprint,
        string comment,
        DateTimeOffset now
    )
    {
        if (ReviewerPersonId != reviewerPersonId)
            throw new HiringConflictException();
        if (comment is null || comment.Length > 8000)
            throw new HiringValidationException("hiring.preparation.comment-invalid");
        ReviewedByPersonId = reviewerPersonId;
        ReviewedByUserId = userId;
        ReviewedByName = reviewerName;
        ReviewedAt = now;
        ReviewedFingerprint = fingerprint;
        ReviewComment = comment.Trim();
        Version++;
    }

    internal OpeningPreparationStatus Status(string currentFingerprint) =>
        ReviewedFingerprint is null ? OpeningPreparationStatus.NotReviewed
        : ReviewedFingerprint == currentFingerprint && ReviewerPersonId == ReviewedByPersonId
            ? OpeningPreparationStatus.Reviewed
        : OpeningPreparationStatus.ChangedSinceReview;
}
