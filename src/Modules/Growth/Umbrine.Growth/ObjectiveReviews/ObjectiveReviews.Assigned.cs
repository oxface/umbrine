using System.Text.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Mentoring;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.ObjectiveReviews;

internal sealed partial class ObjectiveReviews
{
    public async Task<PagedResult<ObjectiveReviewSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var actor = await ReviewerAsync(cancellationToken);
        var needle = MentoringAssignments.Search(search);
        var directory = await people.ListAsync(cancellationToken);
        var rows = await (
            from objective in db.RoadmapObjectives.AsNoTracking()
            join roadmap in db.Roadmaps.AsNoTracking() on objective.RoadmapId equals roadmap.Id
            join currentReview in db.ObjectiveReviews.AsNoTracking()
                on objective.Id equals currentReview.ObjectiveId
                into reviews
            from review in reviews.DefaultIfEmpty()
            where
                roadmap.PersonId != actor.Id
                && db.RoadmapAssessors.Any(a =>
                    a.RoadmapId == roadmap.Id && a.UserId == actor.UserId && a.PersonId == actor.Id
                )
            orderby objective.Id
            select new
            {
                roadmap.PersonId,
                roadmap.State,
                Objective = objective,
                Status = review == null ? ObjectiveReviewStatus.Draft : review.Status,
            }
        ).ToArrayAsync(cancellationToken);
        var matches = rows.Select(x => new
            {
                Row = x,
                Person = directory.SingleOrDefault(p => p.Id == x.PersonId),
            })
            .Where(x =>
                x.Person is not null
                && (
                    MentoringAssignments.Matches(x.Row.Objective.Content.Title, needle)
                    || MentoringAssignments.Matches(x.Person.DisplayName, needle)
                )
            )
            .Select(x => new ObjectiveReviewSummary(
                x.Person!.Slug,
                x.Person.DisplayName,
                x.Row.Objective.Slug,
                x.Row.Objective.Content.Title,
                x.Row.Status,
                x.Row.State == RoadmapState.Active
                    && (
                        x.Row.Status
                        is ObjectiveReviewStatus.AgreementPending
                            or ObjectiveReviewStatus.ClaimPending
                    ),
                false,
                x.Row.Objective.RoadmapId
            ))
            .ToArray();
        return new(
            matches.Skip(offset).Take(page.PageSize).ToArray(),
            page.PageIndex,
            page.PageSize,
            matches.Length
        );
    }

    async Task<ObjectiveReviewWorkspace> IAssignedObjectiveReviews.GetAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    )
    {
        var objective = await AssignedObjectiveAsync(objectiveSlug, cancellationToken);
        var personId = await db
            .Roadmaps.AsNoTracking()
            .Where(x => x.Id == objective.RoadmapId)
            .Select(x => x.PersonId)
            .SingleAsync(cancellationToken);
        var person =
            (await people.ListAsync(cancellationToken)).SingleOrDefault(x => x.Id == personId)
            ?? throw new GrowthNotFoundException();
        return new(
            person.Slug,
            person.DisplayName,
            objective.ToDetail(),
            await DetailAsync(objective, cancellationToken)
        );
    }

    public async Task<SkillRevision> SkillAsync(
        string objectiveSlug,
        string skillSlug,
        int revision,
        CancellationToken cancellationToken
    )
    {
        var objective = await AssignedObjectiveAsync(objectiveSlug, cancellationToken);
        var records = await RecordsAsync(objective.Id, cancellationToken);
        var references = objective.Content.Requirements.Concat(
            records
                .Where(x => x.Kind == "agreement-request")
                .SelectMany(x => x.Read<ObjectiveAgreementRequest>().Scope.Requirements)
        );
        var key = objective.Id.ToString("D");
        var history = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(x => x.SubjectType == "roadmap-objective" && x.SubjectKey == key)
            .Select(x => x.Details)
            .ToArrayAsync(cancellationToken);
        references = references.Concat(
            history
                .Where(x => x.TryGetProperty("Snapshot", out _))
                .SelectMany(x =>
                    x.GetProperty("Snapshot")
                        .Deserialize<RoadmapObjectiveDetail>()!
                        .Content.Requirements
                )
        );
        if (!references.Any(x => x.SkillSlug == skillSlug && x.Revision == revision))
            throw new GrowthNotFoundException();
        return await framework.RequireSkillAsync(skillSlug, revision, cancellationToken);
    }

    public async Task<PagedResult<GrowthHistoryEntry>> HistoryAsync(
        string objectiveSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var objective = await AssignedObjectiveAsync(objectiveSlug, cancellationToken);
        return await audit.HistoryAsync("roadmap-objective", objective.Id, page, cancellationToken);
    }

    private async Task RequireCurrentReviewerAsync(
        RoadmapObjective objective,
        long expectedAssignmentVersion,
        CancellationToken cancellationToken
    )
    {
        var actor = await ReviewerAsync(cancellationToken);
        var assignment = await assessors.GetAsync(objective.RoadmapId, cancellationToken);
        if (
            !assignment.Assessors.Any(x =>
                x.Actor.UserId == actor.UserId && x.Actor.PersonId == actor.Id && x.IsReady
            )
        )
            throw new GrowthNotFoundException();
        if (assignment.Version != expectedAssignmentVersion)
            throw new GrowthConflictException();
        if (
            await db.Roadmaps.AnyAsync(
                x => x.Id == objective.RoadmapId && x.PersonId == actor.Id,
                cancellationToken
            )
        )
            throw new GrowthNotFoundException();
    }

    public async Task<ObjectiveReviewDetail> DecideAgreementAsync(
        string objectiveSlug,
        DecideObjectiveAgreement request,
        CancellationToken cancellationToken
    )
    {
        var source = await AssignedObjectiveAsync(objectiveSlug, cancellationToken);
        return await ChangeAsync(
            source,
            "objective-agreement.decided",
            async (objective, existing) =>
            {
                var review = RequireReview(existing);
                await RequireCurrentReviewerAsync(
                    objective,
                    request.ExpectedAssignmentVersion,
                    cancellationToken
                );
                review.EnsureVersion(request.ExpectedVersion);
                ValidateExplanation(request.Explanation);
                if (
                    review.Status != ObjectiveReviewStatus.AgreementPending
                    || review.AgreementRequestId != request.RequestId
                )
                    throw new GrowthConflictException();
                var agreement = (await RecordsAsync(objective.Id, cancellationToken))
                    .Single(x => x.Id == request.RequestId)
                    .Read<ObjectiveAgreementRequest>();
                if (
                    !ObjectiveWriteLock.SameScope(
                        agreement.Scope,
                        ObjectiveWriteLock.Scope(objective)
                    )
                )
                    throw new GrowthConflictException();
                var id = Guid.CreateVersion7(clock.GetUtcNow());
                Record(
                    objective,
                    id,
                    "agreement-decision",
                    new ObjectiveAgreementDecision(
                        id,
                        request.RequestId,
                        request.IsAgreed,
                        request.Explanation,
                        await ActorAsync(cancellationToken),
                        clock.GetUtcNow()
                    )
                );
                review.AgreedRequestId = request.IsAgreed ? request.RequestId : null;
                review.HasAgreedWork |= request.IsAgreed;
                review.Status = request.IsAgreed
                    ? ObjectiveReviewStatus.Agreed
                    : ObjectiveReviewStatus.AgreementReturned;
                review.Version++;
            },
            cancellationToken
        );
    }

    public async Task<ObjectiveReviewDetail> DecideClaimAsync(
        string objectiveSlug,
        DecideObjectiveClaim request,
        CancellationToken cancellationToken
    )
    {
        var source = await AssignedObjectiveAsync(objectiveSlug, cancellationToken);
        return await ChangeAsync(
            source,
            "objective-claim.decided",
            async (objective, existing) =>
            {
                var review = RequireReview(existing);
                await RequireCurrentReviewerAsync(
                    objective,
                    request.ExpectedAssignmentVersion,
                    cancellationToken
                );
                review.EnsureVersion(request.ExpectedVersion);
                ValidateExplanation(request.Explanation);
                if (
                    review.Status != ObjectiveReviewStatus.ClaimPending
                    || review.CurrentSubmissionId != request.SubmissionId
                )
                    throw new GrowthConflictException();
                var records = await RecordsAsync(objective.Id, cancellationToken);
                var submission = records
                    .Single(x => x.Id == request.SubmissionId)
                    .Read<ObjectiveClaimSubmission>();
                if (submission.AgreementId != review.AgreedRequestId)
                    throw new GrowthConflictException();
                var agreement = records
                    .Single(x => x.Id == submission.AgreementId)
                    .Read<ObjectiveAgreementRequest>();
                await ValidateFindingsAsync(
                    request,
                    agreement,
                    submission,
                    records,
                    cancellationToken
                );
                var findings = request
                    .Findings.Select(x => new ObjectiveFinding(
                        Guid.CreateVersion7(clock.GetUtcNow()),
                        x
                    ))
                    .ToArray();
                var id = Guid.CreateVersion7(clock.GetUtcNow());
                Record(
                    objective,
                    id,
                    "claim-decision",
                    new ObjectiveClaimDecision(
                        id,
                        submission.Id,
                        request.IsAccepted,
                        request.Explanation,
                        findings,
                        request.RetainedFindingIds.ToArray(),
                        await ActorAsync(cancellationToken),
                        clock.GetUtcNow()
                    )
                );
                review.Status = request.IsAccepted
                    ? ObjectiveReviewStatus.Accepted
                    : ObjectiveReviewStatus.ClaimReturned;
                review.Version++;
                if (request.IsAccepted)
                {
                    objective.Accept(submission.Description, clock.GetUtcNow());
                    audit.Stage(
                        "roadmap-objective",
                        objective.Id,
                        objective.Version,
                        "roadmap-objective.accepted",
                        objective.ToDetail()
                    );
                }
            },
            cancellationToken
        );
    }

    private async Task ValidateFindingsAsync(
        DecideObjectiveClaim request,
        ObjectiveAgreementRequest agreement,
        ObjectiveClaimSubmission submission,
        ObjectiveReviewRecord[] records,
        CancellationToken cancellationToken
    )
    {
        if (
            request.Findings is null
            || request.RetainedFindingIds is null
            || request.Findings.Count > 100
            || request.RetainedFindingIds.Count > 100
            || request.RetainedFindingIds.Distinct().Count() != request.RetainedFindingIds.Count
        )
            throw new GrowthValidationException("growth.review.findings-invalid");
        var evidence = submission
            .Progress.SelectMany(p => p.Evidence.Select((_, i) => $"{p.Key}:{i}"))
            .ToHashSet(StringComparer.Ordinal);
        foreach (var finding in request.Findings)
        {
            if (
                finding is null
                || !Enum.IsDefined(finding.Outcome)
                || string.IsNullOrWhiteSpace(finding.Explanation)
                || finding.Explanation.Length > 16000
                || finding.EvidenceKeys is null
                || finding.EvidenceKeys.Count > 4000
                || finding.EvidenceKeys.Any(x => !evidence.Contains(x))
                || finding.EvidenceKeys.Distinct(StringComparer.Ordinal).Count()
                    != finding.EvidenceKeys.Count
                || (
                    finding.Requirement is null
                    && (
                        string.IsNullOrWhiteSpace(finding.CustomRequirement)
                        || finding.CustomRequirement.Length > 2000
                    )
                )
                || (
                    finding.Requirement is not null
                    && !string.IsNullOrEmpty(finding.CustomRequirement)
                )
            )
                throw new GrowthValidationException("growth.review.findings-invalid");
            if (finding.Requirement is { } reference)
            {
                if (
                    !agreement.Scope.Requirements.Any(x =>
                        x.SkillSlug == reference.SkillSlug && x.Revision == reference.Revision
                    )
                )
                    throw new GrowthValidationException("growth.review.findings-invalid");
                var skill = await framework.RequireSkillAsync(
                    reference.SkillSlug,
                    reference.Revision,
                    cancellationToken
                );
                if (
                    reference.PointKey is null
                    || !skill.Content.Levels.Any(level =>
                        level.Key == reference.LevelKey
                        && level.Points.Any(point => point.Key == reference.PointKey)
                    )
                    || !agreement.Scope.Requirements.Any(x =>
                        x.SkillSlug == reference.SkillSlug
                        && x.Revision == reference.Revision
                        && PointInScope(x, reference, skill.Content.Levels)
                    )
                )
                    throw new GrowthValidationException("growth.review.findings-invalid");
            }
        }

        var submissions = records
            .Where(x => x.Kind == "claim-submission")
            .Select(x => x.Read<ObjectiveClaimSubmission>())
            .ToDictionary(x => x.Id);
        var reusable = records
            .Where(x => x.Kind == "claim-decision")
            .Select(x => x.Read<ObjectiveClaimDecision>())
            .Where(x => submissions[x.SubmissionId].AgreementId == submission.AgreementId)
            .SelectMany(x => x.Findings)
            .Where(x => x.Content.Outcome == ObjectiveFindingOutcome.Demonstrated)
            .Select(x => x.Id)
            .ToHashSet();
        if (request.RetainedFindingIds.Any(x => !reusable.Contains(x)))
            throw new GrowthValidationException("growth.review.findings-invalid");
    }

    private static void ValidateExplanation(string explanation)
    {
        if (string.IsNullOrWhiteSpace(explanation) || explanation.Length > 16000)
            throw new GrowthValidationException("growth.review.explanation-required");
    }

    private static bool PointInScope(
        ObjectiveRequirement scope,
        ObjectiveRequirement reference,
        IReadOnlyList<SkillLevelDraft> levels
    )
    {
        if (scope.PointKey is not null)
            return scope == reference;
        var selected = levels
            .Select((level, index) => (level, index))
            .Single(x => x.level.Key == scope.LevelKey);
        var target = levels
            .Select((level, index) => (level, index))
            .Single(x => x.level.Key == reference.LevelKey);
        return selected.index == target.index
            || (
                selected.index > target.index
                && selected.level.IncludesLowerLevels
                && string.IsNullOrWhiteSpace(selected.level.LowerLevelExceptions)
            );
    }
}
