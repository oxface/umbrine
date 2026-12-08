using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Workflows;

namespace Umbrine.Hiring.Workflows;

internal sealed class HiringPipelineCase
{
    public Guid OrganizationId { get; private init; }
    public Guid ConsiderationId { get; private init; }
    public Guid TemplateId { get; private init; }
    public int Revision { get; private init; }
    public Guid CoordinatorId { get; private init; }
    public long Version { get; private set; } = 1;
    public int StagePosition { get; private set; }
    public HiringPipelineState State { get; private set; } = HiringPipelineState.Active;
    public HiringOfferState? Offer { get; private set; }
    public DateOnly? StartDate { get; private set; }
    public string HiredName { get; private set; } = "";
    public string? HiredEmail { get; private set; }
    public string ExternalReference { get; private set; } = "";
    public long AssignmentVersion { get; private set; }
    public Guid[] ApproverIds { get; private set; } = [];
    public List<HiringPipelineAssessment> Assessments { get; private set; } = [];
    public List<HiringPipelineDecision> Decisions { get; private init; } = [];

    internal static HiringPipelineCase Begin(
        Guid organizationId,
        Guid considerationId,
        Guid coordinatorId,
        OpeningHiringWorkflowRow selection
    ) =>
        new()
        {
            OrganizationId = organizationId,
            ConsiderationId = considerationId,
            CoordinatorId = coordinatorId,
            TemplateId = selection.PlanTemplateId ?? selection.TemplateId,
            Revision = selection.Revision,
        };

    internal void SnapshotHireIdentity(string name, string email)
    {
        HiredName = name.Trim();
        HiredEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
    }

    internal void CheckVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new HiringConflictException();
    }

    /// <summary>
    /// Reports whether the actor coordinates the case, is a current-stage approver or is a
    /// current-stage assessor. These participants can list and read the consideration.
    /// </summary>
    /// <remarks>Requires loaded assessments. <see cref="HiringPipelineAccess.ListedConsiderationIds"/> is the query form.</remarks>
    internal bool IsListedParticipant(Guid actor) =>
        CoordinatorId == actor
        || ApproverIds.Contains(actor)
        || Assessments.Any(assessment =>
            assessment.StagePosition == StagePosition && assessment.AssessorIds.Contains(actor)
        );

    /// <summary>
    /// Reports whether the actor has a recorded approval at any stage. Such a past approver keeps
    /// pipeline-only access after advance or reassignment but is not listed.
    /// </summary>
    /// <remarks>Requires loaded decisions. Assignment without an approval does not count.</remarks>
    internal bool IsPastApprover(Guid actor) =>
        Decisions.Any(decision =>
            decision.Action == HiringPipelineAction.Approve && decision.ActorId == actor
        );

    internal void Assign(
        AssignHiringStage request,
        IReadOnlyList<HiringPipelineAssessment> assessments
    )
    {
        CheckVersion(request.ExpectedVersion);
        foreach (var current in assessments)
        {
            var previous = Assessments.SingleOrDefault(row =>
                row.StagePosition == StagePosition
                && row.InterviewPosition == current.InterviewPosition
            );
            if (previous is null)
                Assessments.Add(current);
            else
                previous.Reassign(current.SessionId, current.AssessorIds);
        }

        Assessments.RemoveAll(row =>
            row.StagePosition == StagePosition
            && assessments.All(current => current.InterviewPosition != row.InterviewPosition)
        );
        ApproverIds = request.ApproverIds.ToArray();
        AssignmentVersion = Version + 1;
        Version++;
    }

    internal void AttachSession(int position, Guid sessionId, Guid[] assessorIds)
    {
        if (
            Assessments.Any(row =>
                row.StagePosition == StagePosition && row.InterviewPosition == position
            )
        )
            throw new HiringConflictException();

        Assessments.Add(HiringPipelineAssessment.Assign(this, position, sessionId, assessorIds));
        AssignmentVersion = ++Version;
    }

    internal IEnumerable<HiringPipelineDecision> PriorHandoffs(int stagePosition) =>
        Decisions
            .Where(decision =>
                decision.StagePosition < stagePosition
                && decision.Action == HiringPipelineAction.Advance
                && decision.HandoffNotes.Length > 0
            )
            .OrderBy(decision => decision.StagePosition);

    internal void Record(
        RecordHiringPipelineAction request,
        Guid actorId,
        DateTimeOffset occurredAt,
        string evidenceVersion,
        Guid[] evidenceIds
    )
    {
        CheckVersion(request.ExpectedVersion);
        if (
            request.Reason is null
            || request.Reason.Length > 4000
            || request.ExternalReference?.Length > 500
            || request.HandoffNotes?.Length > 4000
            || (
                request.Action != HiringPipelineAction.Advance
                && !string.IsNullOrWhiteSpace(request.HandoffNotes)
            )
        )
            throw new HiringValidationException("hiring.workflow.action-invalid");
        if (
            (
                request.Action
                is HiringPipelineAction.Hold
                    or HiringPipelineAction.Decline
                    or HiringPipelineAction.Withdraw
                    or HiringPipelineAction.Clarify
                    or HiringPipelineAction.DeclineOffer
                    or HiringPipelineAction.KeepPriorDecision
                    or HiringPipelineAction.DeclineAfterCorrection
            ) && string.IsNullOrWhiteSpace(request.Reason)
        )
            throw new HiringValidationException("hiring.workflow.reason-required");

        Decisions.Add(
            HiringPipelineDecision.Record(
                this,
                request,
                actorId,
                occurredAt,
                evidenceVersion,
                evidenceIds
            )
        );
        switch (request.Action)
        {
            case HiringPipelineAction.Advance:
                StagePosition++;
                AssignmentVersion = 0;
                ApproverIds = [];
                break;
            case HiringPipelineAction.Hold:
                State = HiringPipelineState.Held;
                break;
            case HiringPipelineAction.Resume:
                State = HiringPipelineState.Active;
                break;
            case HiringPipelineAction.Decline:
            case HiringPipelineAction.DeclineAfterCorrection:
                State = HiringPipelineState.Declined;
                break;
            case HiringPipelineAction.Withdraw:
                State = HiringPipelineState.Withdrawn;
                if (Offer.HasValue)
                    Offer = HiringOfferState.Withdrawn;
                break;
            case HiringPipelineAction.SendOffer:
                Offer = HiringOfferState.Sent;
                ExternalReference = request.ExternalReference?.Trim() ?? "";
                break;
            case HiringPipelineAction.AcceptOffer:
                Offer = HiringOfferState.Accepted;
                break;
            case HiringPipelineAction.DeclineOffer:
                Offer = HiringOfferState.Declined;
                State = HiringPipelineState.Declined;
                break;
            case HiringPipelineAction.ConfirmHire:
                StartDate = request.StartDate
                    ?? throw new HiringValidationException("hiring.workflow.start-date-required");
                State = HiringPipelineState.Hired;
                break;
        }

        Version++;
    }
}

internal sealed class HiringPipelineAssessment
{
    public Guid OrganizationId { get; private init; }
    public Guid ConsiderationId { get; private init; }
    public int StagePosition { get; private init; }
    public int InterviewPosition { get; private init; }
    public Guid SessionId { get; private set; }
    public Guid[] AssessorIds { get; private set; } = [];

    internal static HiringPipelineAssessment Assign(
        HiringPipelineCase pipeline,
        int position,
        Guid sessionId,
        Guid[] assessors
    ) =>
        new()
        {
            OrganizationId = pipeline.OrganizationId,
            ConsiderationId = pipeline.ConsiderationId,
            StagePosition = pipeline.StagePosition,
            InterviewPosition = position,
            SessionId = sessionId,
            AssessorIds = assessors,
        };

    internal void Reassign(Guid sessionId, Guid[] assessors)
    {
        SessionId = sessionId;
        AssessorIds = assessors;
    }
}

internal sealed class HiringPipelineDecision
{
    public Guid OrganizationId { get; private init; }
    public Guid ConsiderationId { get; private init; }
    public long Version { get; private init; }
    public int StagePosition { get; private init; }
    public HiringPipelineAction Action { get; private init; }
    public Guid ActorId { get; private init; }
    public DateTimeOffset OccurredAt { get; private init; }
    public string Reason { get; private init; } = "";
    public string HandoffNotes { get; private init; } = "";
    public string EvidenceVersion { get; private init; } = "";
    public Guid[] EvidenceIds { get; private init; } = [];

    internal static HiringPipelineDecision Record(
        HiringPipelineCase row,
        RecordHiringPipelineAction request,
        Guid actorId,
        DateTimeOffset occurredAt,
        string evidenceVersion,
        Guid[] evidenceIds
    ) =>
        new()
        {
            OrganizationId = row.OrganizationId,
            ConsiderationId = row.ConsiderationId,
            Version = row.Version + 1,
            StagePosition = row.StagePosition,
            Action = request.Action,
            ActorId = actorId,
            OccurredAt = occurredAt,
            Reason = request.Reason.Trim(),
            HandoffNotes = request.HandoffNotes?.Trim() ?? "",
            EvidenceVersion = evidenceVersion,
            EvidenceIds = evidenceIds,
        };

    internal HiringStageHandoff ToHandoff(string stageName) => new(stageName, HandoffNotes);

    internal HiringPipelineEvent ToContract() =>
        new(StagePosition, Action, ActorId, OccurredAt, Reason);
}
