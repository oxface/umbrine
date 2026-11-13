using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed class ObjectiveReview
{
    public Guid OrganizationId { get; set; }
    public Guid ObjectiveId { get; set; }
    public long Version { get; set; }
    public long AssignmentVersion { get; set; }
    public Guid? ApproverUserId { get; set; }
    public Guid? ApproverPersonId { get; set; }
    public string ApproverName { get; set; } = "";
    public ObjectiveReviewStatus Status { get; set; }
    public Guid? AgreementRequestId { get; set; }
    public Guid? AgreedRequestId { get; set; }
    public Guid? CurrentSubmissionId { get; set; }
    public bool HasAgreedWork { get; set; }

    internal void EnsureVersion(long version)
    {
        if (Version != version)
            throw new GrowthConflictException();
    }

    internal void EnsureAssignment(long version)
    {
        if (AssignmentVersion != version)
            throw new GrowthConflictException();
    }

    internal void InvalidateScope()
    {
        if (
            Status
            is not (ObjectiveReviewStatus.AgreementReturned or ObjectiveReviewStatus.ClaimReturned)
        )
            Status = ObjectiveReviewStatus.Draft;
        AgreementRequestId = null;
        AgreedRequestId = null;
        CurrentSubmissionId = null;
        Version++;
    }
}

internal sealed class ObjectiveClaimDraftRow
{
    public Guid OrganizationId { get; set; }
    public Guid ObjectiveId { get; set; }
    public long Version { get; set; }
    public string Description { get; set; } = "";
    public string[] ProgressKeys { get; set; } = [];

    internal ObjectiveClaimDraft ToDetail() => new(Version, Description, ProgressKeys);
}

internal sealed class ObjectiveReviewRecord
{
    public Guid OrganizationId { get; set; }
    public Guid Id { get; set; }
    public Guid ObjectiveId { get; set; }
    public string Kind { get; set; } = "";
    public DateTimeOffset RecordedAt { get; set; }
    public JsonDocument Content { get; set; } = null!;

    internal static ObjectiveReviewRecord Create(
        Guid organizationId,
        Guid objectiveId,
        Guid id,
        string kind,
        DateTimeOffset now,
        object content
    ) =>
        new()
        {
            OrganizationId = organizationId,
            ObjectiveId = objectiveId,
            Id = id,
            Kind = kind,
            RecordedAt = now,
            Content = JsonSerializer.SerializeToDocument(content),
        };

    internal T Read<T>() => Content.Deserialize<T>()!;
}
