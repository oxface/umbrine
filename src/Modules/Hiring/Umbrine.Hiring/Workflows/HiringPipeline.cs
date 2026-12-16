using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Considerations.Screening;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Screening;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Interviews;
using Umbrine.Hiring.Interviews.Reports;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Hiring.Workflows;

internal sealed class HiringPipeline(
    HiringDbContext db,
    CandidateAuthorization authorization,
    IPipelineScreeningRead screening,
    IOrganizationMemberDirectory members,
    IBusinessResponsibilityReadiness readiness,
    IConfirmedHireEmployment employment,
    CandidateAudit audit,
    WorkflowCorrections corrections,
    InterviewSessionAccess interviewAccess,
    TimeProvider clock
) : IHiringPipeline
{
    public async Task<IReadOnlyList<HiringWorkflowMember>> ListMembersAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        var ready = await ReadApproverReadinessAsync(cancellationToken);
        return (await members.ListActiveAsync(cancellationToken))
            .Select(member => new HiringWorkflowMember(
                member.UserId,
                member.DisplayName,
                ready.Contains(member.UserId)
            ))
            .ToArray();
    }

    public async Task<HiringPipelineDetail?> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    )
    {
        var (consideration, row, access) = await ReadAsync(considerationSlug, cancellationToken);
        if (row is null)
            return null;

        return await ProjectAsync(consideration, row, access, cancellationToken);
    }

    public Task<HiringPipelineDetail> BeginAsync(
        string considerationSlug,
        int expectedTemplateRevision,
        long expectedPlanVersion,
        CancellationToken cancellationToken
    ) =>
        WriteAsync(
            considerationSlug,
            async (consideration, row, access) =>
            {
                if (
                    !access.CanMaintain
                    || !access.CanDecide
                    || (consideration.OwnerId != authorization.CurrentUserId && !access.CanViewAll)
                )
                    throw new AccessDeniedException();
                if (row is not null)
                    return row;

                var selection = await db.Set<OpeningHiringWorkflowRow>()
                    .SingleOrDefaultAsync(
                        x => x.OpeningId == consideration.OpeningId,
                        cancellationToken
                    )
                    ?? throw new HiringValidationException(
                        "hiring.workflow.opening-template-required"
                    );
                if (
                    selection.Revision != expectedTemplateRevision
                    || selection.Version != expectedPlanVersion
                )
                    throw new HiringConflictException();

                row = HiringPipelineCase.Begin(
                    db.RequiredOrganization,
                    consideration.Id,
                    authorization.CurrentUserId,
                    selection
                );
                db.Add(row);
                audit.Stage(
                    "consideration",
                    consideration.Id,
                    "consideration.workflow-started",
                    new
                    {
                        row.TemplateId,
                        row.Revision,
                        row.CoordinatorId,
                    }
                );
                return row;
            },
            cancellationToken
        );

    public Task<HiringPipelineDetail> AssignAsync(
        string considerationSlug,
        AssignHiringStage request,
        CancellationToken cancellationToken
    ) =>
        WriteAsync(
            considerationSlug,
            async (consideration, existing, access) =>
            {
                var row = RequireCase(existing);
                if (!access.CanMaintain || row.CoordinatorId != authorization.CurrentUserId)
                    throw new AccessDeniedException();
                row.CheckVersion(request.ExpectedVersion);
                var template = await TemplateAsync(row, cancellationToken);
                var stage = template.Stages[row.StagePosition];
                if (
                    row.State != HiringPipelineState.Active
                    || request.Reason is null
                    || request.Reason.Length > 4000
                    || request.ApproverIds is null
                    || request.ApproverIds.Count != stage.ApproverRoles.Count
                    || request.ApproverIds.Distinct().Count() != request.ApproverIds.Count
                    || request.Assessments is null
                    || request.Assessments.Count > stage.Interviews.Count
                    || request.Assessments.Any(x =>
                        x is null
                        || x.InterviewPosition < 0
                        || x.InterviewPosition >= stage.Interviews.Count
                        || string.IsNullOrWhiteSpace(x.SessionSlug)
                        || x.AssessorIds is not { Count: > 0 and <= 20 }
                        || x.AssessorIds.Count
                            < stage.Interviews[x.InterviewPosition].RequiredAssessorCount
                        || x.AssessorIds.Distinct().Count() != x.AssessorIds.Count
                    )
                    || request.Assessments.DistinctBy(x => x.InterviewPosition).Count()
                        != request.Assessments.Count
                    || request.Assessments.DistinctBy(x => x.SessionSlug).Count()
                        != request.Assessments.Count
                )
                    throw new HiringValidationException("hiring.workflow.assignment-invalid");
                if (row.AssignmentVersion != 0 && string.IsNullOrWhiteSpace(request.Reason))
                    throw new HiringValidationException("hiring.workflow.reason-required");

                var activeIds = (await members.ListActiveAsync(cancellationToken))
                    .Select(x => x.UserId)
                    .ToHashSet();
                if (
                    request
                        .ApproverIds.Concat(request.Assessments.SelectMany(x => x.AssessorIds))
                        .Any(id => !activeIds.Contains(id))
                )
                    throw new HiringValidationException("hiring.workflow.member-unavailable");

                var assessments = new List<HiringPipelineAssessment>();
                foreach (var assignment in request.Assessments)
                {
                    var session = await db
                        .InterviewSessions.AsNoTracking()
                        .AsSplitQuery()
                        .SingleOrDefaultAsync(
                            x =>
                                x.ConsiderationId == consideration.Id
                                && x.Slug == assignment.SessionSlug
                                && x.ActivityKey
                                    == WorkflowInterviewActivity.Key(
                                        row.StagePosition,
                                        assignment.InterviewPosition
                                    ),
                            cancellationToken
                        );
                    if (
                        session is null
                        || assignment.AssessorIds.Any(id =>
                            id != session.OwnerId
                            && !session.Participants.Any(person => person.SharedUserId == id)
                        )
                    )
                        throw new HiringValidationException("hiring.workflow.assessor-unavailable");

                    assessments.Add(
                        HiringPipelineAssessment.Assign(
                            row,
                            assignment.InterviewPosition,
                            session.Id,
                            assignment.AssessorIds.ToArray()
                        )
                    );
                }

                row.Assign(request, assessments);
                audit.Stage(
                    "consideration",
                    consideration.Id,
                    "consideration.workflow-assigned",
                    new
                    {
                        row.StagePosition,
                        request.Reason,
                        request.ApproverIds,
                        request.Assessments,
                    }
                );
                return row;
            },
            cancellationToken
        );

    public Task<HiringPipelineDetail> RecordAsync(
        string considerationSlug,
        RecordHiringPipelineAction request,
        CancellationToken cancellationToken
    ) =>
        WriteAsync(
            considerationSlug,
            async (consideration, existing, access) =>
            {
                var row = RequireCase(existing);
                if (!access.CanDecide)
                    throw new AccessDeniedException();

                var actor = authorization.CurrentUserId;
                var isApproverAction =
                    request.Action is HiringPipelineAction.Approve or HiringPipelineAction.Clarify;
                var reviewingCorrection =
                    request.Action
                    is HiringPipelineAction.KeepPriorDecision
                        or HiringPipelineAction.DeclineAfterCorrection;
                if (
                    !reviewingCorrection
                    && (
                        isApproverAction
                            ? !row.ApproverIds.Contains(actor)
                            : row.CoordinatorId != actor
                    )
                )
                    throw new AccessDeniedException();
                if (
                    request.Action == HiringPipelineAction.ConfirmHire
                    && row.State == HiringPipelineState.Hired
                    && row.StartDate == request.StartDate
                )
                    return row;

                row.CheckVersion(request.ExpectedVersion);
                // The projection, the stale check and the recorded basis share one correction read.
                var correction = await corrections.FindAsync(row, cancellationToken);
                var view = await ProjectAsync(
                    consideration,
                    row,
                    access,
                    correction,
                    cancellationToken
                );
                if (!view.AvailableActions.Contains(request.Action))
                    throw new HiringValidationException("hiring.workflow.action-unavailable");

                var (evidenceVersion, evidenceIds) = reviewingCorrection
                    ? (correction!.EvidenceVersion, correction.Publications)
                    : (view.EvidenceVersion, view.Reports.Select(x => x.PublicationId).ToArray());
                if (
                    (
                        request.Action
                        is HiringPipelineAction.Approve
                            or HiringPipelineAction.Advance
                            or HiringPipelineAction.KeepPriorDecision
                            or HiringPipelineAction.DeclineAfterCorrection
                    )
                    && evidenceVersion != request.EvidenceVersion
                )
                    throw new HiringConflictException();

                if (request.Action == HiringPipelineAction.ConfirmHire)
                {
                    var identity = await db
                        .Candidates.AsNoTracking()
                        .Where(x => x.Id == consideration.CandidateId)
                        .Select(x => new { x.Name, x.Email })
                        .SingleAsync(cancellationToken);
                    if (
                        string.IsNullOrWhiteSpace(identity.Name)
                        || request.StartDate is null
                        || request.StartDate.Value.Year is < 1900 or > 9900
                    )
                        throw new HiringValidationException("hiring.workflow.hire-details-invalid");

                    row.SnapshotHireIdentity(identity.Name, identity.Email);
                }

                row.Record(request, actor, clock.GetUtcNow(), evidenceVersion, evidenceIds);
                audit.Stage(
                    "consideration",
                    consideration.Id,
                    "consideration.workflow-transitioned",
                    row.Decisions[^1]
                );
                return row;
            },
            cancellationToken
        );

    private async Task<(
        Consideration Consideration,
        HiringPipelineCase? Row,
        ConsiderationAccess Access
    )> ReadAsync(string slug, CancellationToken cancellationToken)
    {
        var access = await authorization.GetConsiderationAccessAsync(cancellationToken);
        if (!access.CanView)
            throw new AccessDeniedException();

        var actor = authorization.CurrentUserId;
        var consideration = await db
            .Considerations.AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
            ?? throw new ConsiderationNotFoundException();
        var row = await db.Set<HiringPipelineCase>()
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.ConsiderationId == consideration.Id, cancellationToken);
        if (
            !access.CanViewAll
            && consideration.OwnerId != actor
            && !(row is not null && HiringPipelineAccess.CanReadPipeline(row, actor))
        )
            throw new ConsiderationNotFoundException();

        return (consideration, row, access);
    }

    private async Task<HiringWorkflowTemplate> TemplateAsync(
        HiringPipelineCase row,
        CancellationToken cancellationToken
    ) =>
        (
            await db.Set<HiringWorkflowRevision>()
                .AsNoTracking()
                .AsSplitQuery()
                .SingleAsync(
                    x => x.TemplateId == row.TemplateId && x.Revision == row.Revision,
                    cancellationToken
                )
        ).ToContract();

    private async Task<HiringPipelineDetail> ProjectAsync(
        Consideration consideration,
        HiringPipelineCase row,
        ConsiderationAccess access,
        CancellationToken cancellationToken
    ) =>
        await ProjectAsync(
            consideration,
            row,
            access,
            await corrections.FindAsync(row, cancellationToken),
            cancellationToken
        );

    private async Task<HiringPipelineDetail> ProjectAsync(
        Consideration consideration,
        HiringPipelineCase row,
        ConsiderationAccess access,
        PendingWorkflowCorrection? correction,
        CancellationToken cancellationToken
    )
    {
        var actor = authorization.CurrentUserId;
        var template = await TemplateAsync(row, cancellationToken);
        var stage = template.Stages[row.StagePosition];
        var active = row.Assessments.Where(x => x.StagePosition == row.StagePosition).ToArray();
        var sessionIds = active.Select(x => x.SessionId).ToArray();
        var retainedSessionIds = row.Assessments.Select(x => x.SessionId).ToArray();
        var sessions = await db
            .InterviewSessions.AsNoTracking()
            .AsSplitQuery()
            .Where(x => sessionIds.Contains(x.Id))
            .ToArrayAsync(cancellationToken);
        var openableInterviews =
            sessionIds.Length == 0
                ? []
                : await InterviewSessionQueries
                    .Visible(
                        db,
                        actor,
                        await interviewAccess.SharedPersonIdsAsync(cancellationToken)
                    )
                    .Where(session => sessionIds.Contains(session.Id))
                    .Select(session => session.Slug)
                    .ToArrayAsync(cancellationToken);
        var publications = await (
            from report in db.InterviewReports.AsNoTracking().IgnoreAutoIncludes()
            join published in db.InterviewReportCompletions.AsNoTracking().IgnoreAutoIncludes()
                on report.Id equals published.ReportId
            where retainedSessionIds.Contains(report.SessionId)
            select new
            {
                report.SessionId,
                report.OwnerId,
                published.Id,
                published.Revision,
                published.Summary,
                published.OverallRating,
            }
        ).ToArrayAsync(cancellationToken);
        var reports = active
            .SelectMany(assignment =>
                publications
                    .Where(x =>
                        x.SessionId == assignment.SessionId
                        && assignment.AssessorIds.Contains(x.OwnerId)
                    )
                    .GroupBy(x => x.OwnerId)
                    .Select(group => group.MaxBy(x => x.Revision)!)
                    .Select(x => new HiringPipelineReport(
                        x.Id,
                        x.OwnerId,
                        assignment.StagePosition,
                        assignment.InterviewPosition,
                        x.Revision,
                        x.Summary,
                        x.OverallRating
                    ))
            )
            .OrderBy(x => x.InterviewPosition)
            .ThenBy(x => x.AuthorId)
            .ToArray();
        var ready =
            active.Length == stage.Interviews.Count
            && active.Sum(assignment => assignment.AssessorIds.Length) == reports.Length
            && active.All(assignment =>
                assignment.AssessorIds.All(author =>
                    sessions.Any(session =>
                        session.Id == assignment.SessionId
                        && (
                            session.OwnerId == author
                            || session.Participants.Any(person => person.SharedUserId == author)
                        )
                    )
                )
            );
        var applicationReady =
            stage.Kind == HiringStageKind.ApplicationReview
            && consideration.ScreeningDecision?.Outcome == ScreeningOutcome.ProceedToInterview
            && actor == row.CoordinatorId;
        var screeningReview = applicationReady
            ? await screening.GetForCoordinatorAsync(consideration.Slug, cancellationToken)
            : null;
        var evidence = Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        row.StagePosition,
                        row.AssignmentVersion,
                        Screening = screeningReview?.BasisVersion,
                        Reports = reports.Select(report => report.PublicationId),
                        Clarification = row
                            .Decisions.Where(x =>
                                x.StagePosition == row.StagePosition
                                && x.Action == HiringPipelineAction.Clarify
                            )
                            .Select(x => (long?)x.Version)
                            .Max(),
                    }
                )
            )
        );
        var approvals = row
            .Decisions.Where(x =>
                x.StagePosition == row.StagePosition
                && x.Action == HiringPipelineAction.Approve
                && x.EvidenceVersion == evidence
                && row.ApproverIds.Contains(x.ActorId)
            )
            .Select(x => x.ActorId)
            .Distinct()
            .ToArray();

        var isCoordinator = actor == row.CoordinatorId;
        var isApprover = row.ApproverIds.Contains(actor);
        var isCurrentAssessor = active.Any(assignment => assignment.AssessorIds.Contains(actor));
        var visibleReports = reports
            .Where(x =>
                x.AuthorId == actor || (ready && (isCoordinator || isApprover || isCurrentAssessor))
            )
            .ToArray();
        var clarification = row.Decisions.LastOrDefault(x =>
            x.StagePosition == row.StagePosition && x.Action == HiringPipelineAction.Clarify
        );
        var clarificationPending =
            clarification is not null
            && clarification
                .EvidenceIds.ToHashSet()
                .SetEquals(reports.Select(x => x.PublicationId));
        var actions = Actions(
            row,
            stage,
            access.CanDecide && !consideration.IsArchived,
            isCoordinator,
            isApprover,
            ready && !clarificationPending,
            screeningReview is { IsBasisChanged: false },
            approvals
        );
        if (correction is not null)
        {
            actions.RemoveAll(action =>
                action
                    is HiringPipelineAction.Advance
                        or HiringPipelineAction.Approve
                        or HiringPipelineAction.SendOffer
                        or HiringPipelineAction.AcceptOffer
                        or HiringPipelineAction.ConfirmHire
            );
            if (
                !consideration.IsArchived
                && access.CanDecide
                && correction.Reviewers.Contains(actor)
            )
            {
                if (
                    row.State
                    is HiringPipelineState.Active
                        or HiringPipelineState.Held
                        or HiringPipelineState.Hired
                )
                    actions.Add(HiringPipelineAction.KeepPriorDecision);
                if (row.State is HiringPipelineState.Active or HiringPipelineState.Held)
                    actions.Add(HiringPipelineAction.DeclineAfterCorrection);
            }
        }

        var priorIds = row
            .Decisions.Where(decision => decision.Action == HiringPipelineAction.Advance)
            .SelectMany(decision => decision.EvidenceIds)
            .ToHashSet();
        var correctionIds = correction?.Publications.ToHashSet() ?? [];
        var canReviewCorrection = correction is not null && correction.Reviewers.Contains(actor);
        var priorReports = row
            .Assessments.Where(assignment => assignment.StagePosition < row.StagePosition)
            .SelectMany(assignment =>
                publications
                    .Where(report =>
                        report.SessionId == assignment.SessionId
                        && (
                            (
                                priorIds.Contains(report.Id)
                                && (isCoordinator || report.OwnerId == actor)
                            )
                            || (
                                correctionIds.Contains(report.Id)
                                && (isCoordinator || canReviewCorrection)
                            )
                        )
                    )
                    .Select(report => new HiringPipelineReport(
                        report.Id,
                        report.OwnerId,
                        assignment.StagePosition,
                        assignment.InterviewPosition,
                        report.Revision,
                        report.Summary,
                        report.OverallRating
                    ))
            )
            .OrderBy(report => report.StagePosition)
            .ThenBy(report => report.InterviewPosition)
            .ThenBy(report => report.Revision)
            .ToArray();
        var disclosedFindings = await ReadPublishedFindingsAsync(
            visibleReports.Concat(priorReports).Select(report => report.PublicationId).ToArray(),
            cancellationToken
        );
        HiringPipelineReport AddFindings(HiringPipelineReport report) =>
            report with
            {
                Findings = disclosedFindings[report.PublicationId].ToArray(),
            };

        var stageIds = row
            .ApproverIds.Concat(active.SelectMany(assignment => assignment.AssessorIds))
            .ToHashSet();
        var stagePeople =
            stageIds.Count == 0
                ? []
                : (await members.ListActiveAsync(cancellationToken))
                    .Where(member => stageIds.Contains(member.UserId))
                    .Select(member => new HiringWorkflowMember(member.UserId, member.DisplayName))
                    .ToArray();

        var missingApprovers = Array.Empty<Guid>();
        if (isCoordinator && row.State is HiringPipelineState.Active or HiringPipelineState.Held)
        {
            var awaitingApproval = row.ApproverIds.Except(approvals).ToArray();
            if (awaitingApproval.Length > 0)
            {
                var eligible = await ReadApproverReadinessAsync(cancellationToken);
                missingApprovers = awaitingApproval.Where(id => !eligible.Contains(id)).ToArray();
            }
        }

        return new(
            consideration.Slug,
            row.Version,
            template,
            row.StagePosition,
            row.State,
            row.CoordinatorId,
            row.Offer,
            isCoordinator ? row.StartDate : null,
            isCoordinator ? row.ExternalReference : "",
            row.ApproverIds.ToArray(),
            approvals,
            active
                .Select(assessment => new HiringAssessmentAssignment(
                    assessment.InterviewPosition,
                    sessions.Single(session => session.Id == assessment.SessionId).Slug,
                    assessment.AssessorIds.ToArray()
                ))
                .ToArray(),
            ready,
            correction is not null,
            clarificationPending,
            stagePeople,
            correction?.EvidenceVersion ?? evidence,
            visibleReports.Select(AddFindings).ToArray(),
            priorReports.Select(AddFindings).ToArray(),
            isCoordinator || isApprover || isCurrentAssessor
                ? row.PriorHandoffs(row.StagePosition)
                    .Select(decision =>
                        decision.ToHandoff(template.Stages[decision.StagePosition].Name)
                    )
                    .ToArray()
                : [],
            row.Decisions.Where(decision =>
                    isCoordinator
                    || decision.StagePosition == row.StagePosition
                    || decision.ActorId == actor
                )
                .OrderBy(x => x.Version)
                .Select(x => x.ToContract())
                .ToArray(),
            actions
        )
        {
            ApproversMissingAccess = missingApprovers,
            OpenableInterviewSlugs = openableInterviews,
            EmploymentRecorded =
                isCoordinator
                && row.State == HiringPipelineState.Hired
                && (
                    await employment.FindRecordedSourceIdsAsync(
                        [consideration.Id],
                        cancellationToken
                    )
                ).Contains(consideration.Id),
        };
    }

    private async Task<HashSet<Guid>> ReadApproverReadinessAsync(
        CancellationToken cancellationToken
    ) =>
        (
            await readiness.ListReadyForPrerequisitesAsync(
                CandidateAuthorization.DecisionPrerequisites,
                cancellationToken
            )
        ).ToHashSet();

    private async Task<ILookup<Guid, HiringPipelineFinding>> ReadPublishedFindingsAsync(
        Guid[] admittedPublicationIds,
        CancellationToken cancellationToken
    )
    {
        var rows = await (
            from finding in db.Set<CompletedReportFinding>().AsNoTracking()
            join completion in db.InterviewReportCompletions.AsNoTracking().IgnoreAutoIncludes()
                on finding.CompletionId equals completion.Id
            join report in db.InterviewReports.AsNoTracking().IgnoreAutoIncludes()
                on completion.ReportId equals report.Id
            where admittedPublicationIds.Contains(completion.Id)
            orderby finding.Position
            select new
            {
                completion.Id,
                Finding = new HiringPipelineFinding(
                    db.Set<SessionCriterion>()
                        .Where(criterion =>
                            criterion.SessionId == report.SessionId
                            && criterion.Slug == finding.CriterionSlug
                        )
                        .Select(criterion => criterion.Name)
                        .FirstOrDefault()
                        ?? finding.CriterionSlug,
                    db.Set<SessionRubricLevel>()
                        .Where(level =>
                            level.SessionId == report.SessionId
                            && level.CriterionSlug == finding.CriterionSlug
                            && level.Key == finding.LevelKey
                        )
                        .Select(level => level.Label)
                        .FirstOrDefault(),
                    finding.Evidence,
                    finding.Comment,
                    finding.RequirementGap
                ),
            }
        ).ToArrayAsync(cancellationToken);
        return rows.ToLookup(row => row.Id, row => row.Finding);
    }

    private List<HiringPipelineAction> Actions(
        HiringPipelineCase row,
        HiringWorkflowStage stage,
        bool canDecide,
        bool isCoordinator,
        bool isApprover,
        bool ready,
        bool applicationReady,
        Guid[] approvals
    )
    {
        var actions = new List<HiringPipelineAction>();
        if (!canDecide)
            return actions;
        if (row.State == HiringPipelineState.Held && isCoordinator)
            return
            [
                HiringPipelineAction.Resume,
                HiringPipelineAction.Decline,
                HiringPipelineAction.Withdraw,
            ];
        if (row.State == HiringPipelineState.Hired && isCoordinator)
            return [HiringPipelineAction.Withdraw];
        if (row.State != HiringPipelineState.Active)
            return actions;

        if (isApprover && ready)
        {
            if (!approvals.Contains(authorization.CurrentUserId))
                actions.Add(HiringPipelineAction.Approve);

            actions.Add(HiringPipelineAction.Clarify);
        }

        if (!isCoordinator)
            return actions;

        actions.AddRange([
            HiringPipelineAction.Hold,
            HiringPipelineAction.Decline,
            HiringPipelineAction.Withdraw,
        ]);
        if (stage.Kind == HiringStageKind.Offer)
        {
            switch (row.Offer)
            {
                case null:
                    actions.Add(HiringPipelineAction.SendOffer);
                    break;
                case HiringOfferState.Sent:
                    actions.AddRange([
                        HiringPipelineAction.AcceptOffer,
                        HiringPipelineAction.DeclineOffer,
                    ]);
                    break;
                case HiringOfferState.Accepted:
                    actions.Add(HiringPipelineAction.ConfirmHire);
                    break;
            }
        }
        else if (
            (stage.Kind == HiringStageKind.ApplicationReview ? applicationReady : ready)
            && approvals.Length == stage.ApproverRoles.Count
        )
        {
            actions.Add(HiringPipelineAction.Advance);
        }

        return actions;
    }

    private async Task<HiringPipelineDetail> WriteAsync(
        string slug,
        Func<
            Consideration,
            HiringPipelineCase?,
            ConsiderationAccess,
            Task<HiringPipelineCase>
        > action,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );
            var (consideration, row, access) = await ReadAsync(slug, cancellationToken);
            if (consideration.IsArchived)
                throw new HiringConflictException();

            await ConsiderationQueries.LockContextAsync(db, slug, cancellationToken);
            row = await action(consideration, row, access);
            await db.SaveChangesAsync(cancellationToken);
            var result = await ProjectAsync(consideration, row, access, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation
                            or PostgresErrorCodes.SerializationFailure
                    }
            )
        {
            throw new HiringConflictException();
        }
    }

    private static HiringPipelineCase RequireCase(HiringPipelineCase? row) =>
        row ?? throw new ConsiderationNotFoundException();
}
