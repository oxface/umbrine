using Umbrine.Hiring.Contracts.Workflows;

namespace Umbrine.Hiring.Workflows;

/// <summary>States which Hiring workflow participants can list a consideration, read its pipeline or receive its notices.</summary>
/// <remarks>
/// <para>
/// Listed participants are the coordinator, the current stage's assigned approvers and the current
/// stage's assessors. Owners and view-all holders are admitted separately by each caller.
/// </para>
/// <para>
/// A past approver has a recorded <see cref="HiringPipelineAction.Approve"/> decision at any stage.
/// Advancing clears the approvers and reassignment replaces them, so the recorded decision is what
/// keeps their pipeline-only access: they can read the pipeline and review a material correction of
/// evidence they approved, but Considerations list and search do not include the case for them.
/// An approver who was replaced before approving keeps nothing from that assignment.
/// </para>
/// <para>
/// The query filters and the in-memory <see cref="HiringPipelineCase"/> checks state the same
/// policy for EF translation and loaded rows respectively; change them together.
/// </para>
/// </remarks>
internal static class HiringPipelineAccess
{
    /// <summary>Selects the considerations listed for the actor through workflow participation, excluding past approvers.</summary>
    internal static IQueryable<Guid> ListedConsiderationIds(
        IQueryable<HiringPipelineCase> pipelines,
        Guid actor
    ) =>
        pipelines
            .Where(row =>
                row.CoordinatorId == actor
                || row.ApproverIds.Contains(actor)
                || row.Assessments.Any(assessment =>
                    assessment.StagePosition == row.StagePosition
                    && assessment.AssessorIds.Contains(actor)
                )
            )
            .Select(row => row.ConsiderationId);

    /// <summary>Selects the considerations whose Workflow the actor coordinates.</summary>
    /// <remarks>
    /// The Workflow's application-review read admits only this subset of the listed participants
    /// to the screening basis. Change it together with <see cref="ListedConsiderationIds"/>.
    /// </remarks>
    internal static IQueryable<Guid> CoordinatedConsiderationIds(
        IQueryable<HiringPipelineCase> pipelines,
        Guid actor
    ) => pipelines.Where(row => row.CoordinatorId == actor).Select(row => row.ConsiderationId);

    /// <summary>Selects the open pipelines whose decision notices the actor may receive.</summary>
    /// <remarks>
    /// Current assessors are omitted because their interview and feedback notices come from their
    /// sessions. For a past approver only correction review can apply, since approval actions require
    /// a current assignment. Declined and withdrawn pipelines are omitted: they offer no decision or
    /// correction-review action. Hired pipelines are candidates only when the actor can decide and
    /// evidence used by an advance decision has a newer publication; correction review and pipeline
    /// admission remain authoritative for the actual notice.
    /// </remarks>
    internal static IQueryable<HiringPipelineCase> NoticeCandidates(
        IQueryable<HiringPipelineCase> pipelines,
        IQueryable<Guid> revisedPublications,
        Guid actor,
        bool canDecide
    ) =>
        pipelines.Where(row =>
            (
                row.State == HiringPipelineState.Active
                || row.State == HiringPipelineState.Held
                || (
                    canDecide
                    && row.State == HiringPipelineState.Hired
                    && row.Decisions.Any(decision =>
                        decision.Action == HiringPipelineAction.Advance
                        && revisedPublications.Any(id => decision.EvidenceIds.Contains(id))
                    )
                )
            )
            && (
                row.CoordinatorId == actor
                || row.ApproverIds.Contains(actor)
                || row.Decisions.Any(decision =>
                    decision.Action == HiringPipelineAction.Approve && decision.ActorId == actor
                )
            )
        );

    /// <summary>Admits listed participants and past approvers to the loaded pipeline.</summary>
    internal static bool CanReadPipeline(HiringPipelineCase row, Guid actor) =>
        row.IsListedParticipant(actor) || row.IsPastApprover(actor);
}
