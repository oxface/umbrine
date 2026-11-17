using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<PerformanceReviewDetail> IncludeSourcesAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await LockAsync(id, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.IncludeSources,
                cancellationToken
            )
            || !(
                access.Employee
                || access.Contribute
                || access.Prepare
                || access.Consolidate
                || access.Return
            )
        )
            throw new AccessDeniedException();
        row.EnsureVersion(expectedVersion);
        row.RequireOpen();
        var sourceVersion = row.SourceVersion;
        await AssembleSourcesAsync(row, access, cancellationToken, includeProgress: true);
        if (
            row.SourceVersion != sourceVersion
            && row.State == PerformanceReviewState.AwaitingApproval
        )
            row.State = PerformanceReviewState.Consolidating;
        row.Version++;
        var detail = await PersistAsync(
            row,
            access,
            "review.sources-included",
            "",
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    private async Task AssembleSourcesAsync(
        PerformanceReview row,
        Admission access,
        CancellationToken cancellationToken,
        bool includeProgress = false
    )
    {
        var existing = (
            await db
                .ReviewSources.Where(x => x.ReviewId == row.Id)
                .Select(x => x.OriginKey)
                .ToArrayAsync(cancellationToken)
        ).ToHashSet();
        void Add(string key, ReviewSource value)
        {
            if (!existing.Add(key))
                return;
            row.SourceVersion++;
            db.ReviewSources.Add(
                new()
                {
                    OrganizationId = row.OrganizationId,
                    ReviewId = row.Id,
                    OriginKey = key,
                    Id = value.Id,
                    Content = JsonSerializer.SerializeToDocument(value),
                }
            );
        }

        await IncludeExperienceAsync(row, access, Add, cancellationToken);

        foreach (var current in await ListAsync(row.PersonId, cancellationToken))
        {
            if (!row.Skills.Any(x => x.SkillSlug == current.SkillSlug))
                continue;
            var key = $"standing:{current.ReviewId:D}:{current.SkillSlug}";
            Add(
                key,
                new(
                    Guid.CreateVersion7(clock.GetUtcNow()),
                    "standing",
                    current.SkillSlug,
                    current.Revision,
                    null,
                    null,
                    current.SkillName,
                    current.IsWithdrawn
                        ? "Prior confirmed level withdrawn"
                        : current.LevelLabel ?? "",
                    "Approved performance review",
                    current.ConfirmedAt,
                    current.LevelKey,
                    [],
                    key,
                    current.ReviewId.ToString("D")
                )
            );
        }

        IQueryable<Roadmaps.Roadmap> roadmaps;
        if (access.Employee)
            roadmaps = db.Roadmaps.AsNoTracking().Where(x => x.PersonId == row.PersonId);
        else
        {
            try
            {
                roadmaps = (await mentoringAccess.ReadableRoadmapsAsync(cancellationToken)).Where(
                    x => x.PersonId == row.PersonId
                );
            }
            catch (AccessDeniedException)
            {
                return;
            }
        }

        foreach (var plan in await roadmaps.ToArrayAsync(cancellationToken))
        foreach (
            var baseline in plan.ToDetail()
                .Content.Baselines.Where(x => row.Skills.Any(s => s.SkillSlug == x.SkillSlug))
        )
        {
            var key =
                $"baseline:{plan.Id:D}:{plan.Version}:{baseline.SkillSlug}:{baseline.Revision}:{baseline.LevelKey}";
            Add(
                key,
                new(
                    Guid.CreateVersion7(clock.GetUtcNow()),
                    "provisional-baseline",
                    baseline.SkillSlug,
                    baseline.Revision,
                    null,
                    null,
                    "Provisional starting level",
                    baseline.Notes,
                    baseline.Source,
                    new DateTimeOffset(
                        baseline.AssessedOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                    ),
                    baseline.LevelKey,
                    [],
                    key,
                    plan.Id.ToString("D")
                )
            );
        }

        var objectives = await (
            from objective in db.RoadmapObjectives.AsNoTracking()
            join roadmap in roadmaps on objective.RoadmapId equals roadmap.Id
            select objective
        ).ToArrayAsync(cancellationToken);
        var ids = objectives.Select(x => x.Id).ToArray();
        var records = await db
            .ObjectiveReviewRecords.AsNoTracking()
            .Where(x => ids.Contains(x.ObjectiveId))
            .ToArrayAsync(cancellationToken);
        var currentReviews = await db
            .ObjectiveReviews.AsNoTracking()
            .Where(x => ids.Contains(x.ObjectiveId))
            .ToDictionaryAsync(x => x.ObjectiveId, cancellationToken);
        foreach (var objective in objectives)
        {
            if (includeProgress)
            {
                var detail = objective.ToDetail();
                foreach (
                    var requirement in detail
                        .Content.Requirements.Where(requirement =>
                            row.Skills.Any(scope =>
                                scope.SkillSlug == requirement.SkillSlug
                                && scope.Revision == requirement.Revision
                                && (
                                    scope.PointKeys.Length == 0
                                    || requirement.PointKey == null
                                    || scope.PointKeys.Contains(requirement.PointKey)
                                )
                            )
                        )
                        .DistinctBy(requirement => (requirement.SkillSlug, requirement.Revision))
                )
                {
                    var key =
                        $"roadmap-progress:{objective.Id:D}:{objective.Version}:{requirement.SkillSlug}";
                    Add(
                        key,
                        new(
                            Guid.CreateVersion7(clock.GetUtcNow()),
                            "roadmap-progress",
                            requirement.SkillSlug,
                            requirement.Revision,
                            null,
                            null,
                            detail.Content.Title,
                            $"Recorded objective state: {detail.State}.\nPlanned activities: {detail.Content.Activities}\nExpected evidence: {detail.Content.EvidenceExpectations}\nCompletion account: {detail.CompletionDescription}",
                            row.PersonName,
                            clock.GetUtcNow(),
                            null,
                            detail.Content.Progress,
                            key,
                            objective.Id.ToString("D")
                        )
                    );
                }
            }

            if (
                !currentReviews.TryGetValue(objective.Id, out var review)
                || review.AgreedRequestId == null
            )
                continue;
            var submissions = records
                .Where(x => x.ObjectiveId == objective.Id && x.Kind == "claim-submission")
                .Select(x => x.Read<ObjectiveClaimSubmission>())
                .Where(x => x.AgreementId == review.AgreedRequestId)
                .ToDictionary(x => x.Id);
            foreach (
                var decision in records
                    .Where(x => x.ObjectiveId == objective.Id && x.Kind == "claim-decision")
                    .Select(x => x.Read<ObjectiveClaimDecision>())
                    .Where(x => submissions.ContainsKey(x.SubmissionId))
            )
            foreach (var finding in decision.Findings)
            {
                var requirement = finding.Content.Requirement;
                if (
                    requirement == null
                    || finding.Content.Outcome == ObjectiveFindingOutcome.NotAssessed
                    || !row.Skills.Any(x =>
                        x.SkillSlug == requirement.SkillSlug
                        && x.Revision == requirement.Revision
                        && (x.PointKeys.Length == 0 || x.PointKeys.Contains(requirement.PointKey))
                    )
                )
                    continue;
                var key = $"objective-finding:{finding.Id:D}";
                var claim = submissions[decision.SubmissionId];
                Add(
                    key,
                    new(
                        Guid.CreateVersion7(clock.GetUtcNow()),
                        "roadmap-finding",
                        requirement.SkillSlug,
                        requirement.Revision,
                        requirement.PointKey,
                        finding.Content.Outcome,
                        objective.ToDetail().Content.Title,
                        finding.Content.Explanation,
                        decision.DecidedBy.DisplayName,
                        decision.DecidedAt,
                        null,
                        FindingEvidence(claim, finding.Content.EvidenceKeys),
                        key,
                        objective.Id.ToString("D")
                    )
                );
            }
        }
    }

    private static RoadmapProgressEntry[] FindingEvidence(
        ObjectiveClaimSubmission claim,
        IReadOnlyList<string> evidenceKeys
    )
    {
        var entries = claim
            .Progress.Select(progress =>
                progress with
                {
                    Notes = evidenceKeys.Contains($"{progress.Key}:notes") ? progress.Notes : "",
                    Evidence = progress
                        .Evidence.Where(
                            (_, index) => evidenceKeys.Contains($"{progress.Key}:{index}")
                        )
                        .ToArray(),
                }
            )
            .Where(x => x.Notes.Length > 0 || x.Evidence.Count > 0)
            .ToList();
        if (evidenceKeys.Contains("claim"))
            entries.Add(
                new(
                    "claim",
                    DateOnly.FromDateTime(claim.SubmittedAt.UtcDateTime),
                    claim.Description,
                    []
                )
            );
        return entries.ToArray();
    }
}
