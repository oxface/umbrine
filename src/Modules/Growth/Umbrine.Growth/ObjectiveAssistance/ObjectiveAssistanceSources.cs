using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.ObjectiveReviews;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.ObjectiveAssistance;

/// <summary>Admits live own-person or assigned-review access and captures only the sources for that operation.</summary>
/// <remarks>Capture does not lock or flush. Callers recheck under normal parent locks before business adoption.</remarks>
internal sealed class ObjectiveAssistanceSources(
    GrowthDbContext db,
    RoadmapAuthorization owners,
    IAssignedObjectiveReviews assigned,
    IPersonnelDirectory people,
    IActorContextAccessor actors,
    RoadmapFramework framework
)
{
    internal async Task<ObjectiveReviewActor> ActorAsync(CancellationToken cancellationToken)
    {
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var userId))
            throw new AccessDeniedException();
        var person =
            await people.FindByUserAsync(userId, cancellationToken)
            ?? throw new AccessDeniedException();
        return new(userId, person.Id, person.DisplayName);
    }

    internal async Task<RoadmapObjective> OwnAsync(string slug, CancellationToken cancellationToken)
    {
        var person = await owners.RequireSelfAsync(cancellationToken);
        return await (
                from objective in db.RoadmapObjectives.AsNoTracking()
                join roadmap in db.Roadmaps.AsNoTracking() on objective.RoadmapId equals roadmap.Id
                where objective.Slug == slug && roadmap.PersonId == person.Id
                select objective
            ).SingleOrDefaultAsync(cancellationToken) ?? throw new GrowthNotFoundException();
    }

    internal async Task<RoadmapObjective> AssignedAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await assigned.GetAsync(slug, cancellationToken);
        return await db
            .RoadmapObjectives.AsNoTracking()
            .SingleAsync(x => x.Slug == slug, cancellationToken);
    }

    internal async Task<bool> CanGenerateAsync(
        RoadmapObjective objective,
        ObjectiveAssistanceKind kind,
        CancellationToken cancellationToken
    )
    {
        var active = await db
            .Roadmaps.AsNoTracking()
            .AnyAsync(
                x => x.Id == objective.RoadmapId && x.State == RoadmapState.Active,
                cancellationToken
            );
        if (
            !active
            || objective.State is RoadmapObjectiveState.Accepted or RoadmapObjectiveState.Cancelled
        )
            return false;
        if (kind == ObjectiveAssistanceKind.Objective)
            return objective.State
                is RoadmapObjectiveState.Planned
                    or RoadmapObjectiveState.InProgress;
        var review = await db
            .ObjectiveReviews.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ObjectiveId == objective.Id, cancellationToken);
        return kind switch
        {
            ObjectiveAssistanceKind.Completion => review?.AgreedRequestId is not null
                && review.Status
                    is ObjectiveReviewStatus.Agreed
                        or ObjectiveReviewStatus.ClaimPending
                        or ObjectiveReviewStatus.ClaimReturned,
            ObjectiveAssistanceKind.SubmittedClaim => review?.Status
                == ObjectiveReviewStatus.ClaimPending
                && review.CurrentSubmissionId is not null,
            _ => false,
        };
    }

    internal async Task<ObjectiveAssistanceInput> CaptureAsync(
        RoadmapObjective objective,
        ObjectiveAssistanceKind kind,
        string instruction,
        CancellationToken cancellationToken
    )
    {
        var review = await db
            .ObjectiveReviews.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ObjectiveId == objective.Id, cancellationToken);
        var records = await db
            .ObjectiveReviewRecords.AsNoTracking()
            .Where(x => x.ObjectiveId == objective.Id)
            .OrderBy(x => x.RecordedAt)
            .ThenBy(x => x.Id)
            .ToArrayAsync(cancellationToken);
        var agreement = records
            .Where(x => x.Kind == "agreement-request")
            .Select(x => x.Read<ObjectiveAgreementRequest>())
            .SingleOrDefault(x => x.Id == review?.AgreedRequestId);
        var submission = records
            .Where(x => x.Kind == "claim-submission")
            .Select(x => x.Read<ObjectiveClaimSubmission>())
            .SingleOrDefault(x => x.Id == review?.CurrentSubmissionId);
        var draft =
            kind == ObjectiveAssistanceKind.Completion
                ? await db
                    .ObjectiveClaimDrafts.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.ObjectiveId == objective.Id, cancellationToken)
                : null;
        var scope =
            kind == ObjectiveAssistanceKind.Objective
                ? ObjectiveWriteLock.Scope(objective)
                : agreement?.Scope ?? ObjectiveWriteLock.Scope(objective);
        if (kind == ObjectiveAssistanceKind.SubmittedClaim && submission is not null)
            scope = records
                .Where(x => x.Kind == "agreement-request")
                .Select(x => x.Read<ObjectiveAgreementRequest>())
                .Single(x => x.Id == submission.AgreementId)
                .Scope;
        var progress = kind switch
        {
            ObjectiveAssistanceKind.SubmittedClaim => submission?.Progress ?? [],
            ObjectiveAssistanceKind.Completion => objective
                .ToDetail()
                .Content.Progress.Where(x => draft?.ProgressKeys.Contains(x.Key) == true)
                .ToArray(),
            _ => [],
        };
        RoadmapPlan? plan = null;
        TargetProfileRevision? target = null;
        if (kind == ObjectiveAssistanceKind.Objective)
        {
            plan = (
                await db
                    .Roadmaps.AsNoTracking()
                    .SingleAsync(x => x.Id == objective.RoadmapId, cancellationToken)
            )
                .ToDetail()
                .Content;
            if (plan.TargetProfile is { } reference)
                target = await framework.RequireProfileAsync(
                    reference.Slug,
                    reference.Revision,
                    cancellationToken
                );
        }

        var references = scope
            .Requirements.Select(x => (x.SkillSlug, x.Revision))
            .Concat(target?.Content.Requirements.Select(x => (x.SkillSlug, x.Revision)) ?? [])
            .Concat(plan?.Baselines.Select(x => (x.SkillSlug, x.Revision)) ?? [])
            .Distinct()
            .OrderBy(x => x.SkillSlug, StringComparer.Ordinal)
            .ThenBy(x => x.Revision);
        var skills = new List<ObjectiveAssistanceSkill>();
        foreach (var reference in references)
            skills.Add(
                new(
                    reference.SkillSlug,
                    await framework.RequireSkillAsync(
                        reference.SkillSlug,
                        reference.Revision,
                        cancellationToken
                    )
                )
            );
        var requirements = Expand(scope, skills);
        IReadOnlyList<ObjectiveFinding> findings =
            kind == ObjectiveAssistanceKind.Objective
                ? []
                : records
                    .Where(x => x.Kind == "claim-decision")
                    .Select(x => x.Read<ObjectiveClaimDecision>())
                    .Where(x =>
                        records
                            .Where(r => r.Kind == "claim-submission")
                            .Select(r => r.Read<ObjectiveClaimSubmission>())
                            .Any(s =>
                                s.Id == x.SubmissionId
                                && s.AgreementId == agreement?.Id
                                && (
                                    kind != ObjectiveAssistanceKind.SubmittedClaim
                                    || s.Id != submission?.Id
                                )
                            )
                    )
                    .SelectMany(x => x.Findings)
                    .Where(x => x.Content.Outcome == ObjectiveFindingOutcome.Demonstrated)
                    .ToArray();
        return new(
            kind,
            instruction,
            kind == ObjectiveAssistanceKind.Objective ? objective.Version : 0,
            draft?.Version ?? 0,
            review?.Version ?? 0,
            await db
                .RoadmapAssessorSets.AsNoTracking()
                .Where(x => x.RoadmapId == objective.RoadmapId)
                .Select(x => (long?)x.Version)
                .SingleOrDefaultAsync(cancellationToken)
                ?? 0,
            new(
                kind == ObjectiveAssistanceKind.Objective ? null : agreement?.Id,
                kind == ObjectiveAssistanceKind.SubmittedClaim ? submission?.Id : null,
                scope,
                kind == ObjectiveAssistanceKind.SubmittedClaim
                    ? submission?.Description ?? ""
                    : draft?.Description ?? "",
                progress
            ),
            plan,
            target,
            skills,
            requirements,
            findings
        );
    }

    internal static ObjectiveCoverageRequirement[] Expand(
        ObjectiveAgreementScope scope,
        IReadOnlyList<ObjectiveAssistanceSkill> skills
    )
    {
        var result = new Dictionary<string, ObjectiveCoverageRequirement>(StringComparer.Ordinal);
        foreach (var reference in scope.Requirements)
        {
            var skill = skills.Single(x =>
                x.Slug == reference.SkillSlug && x.Revision.Number == reference.Revision
            );
            var levels = skill.Revision.Content.Levels;
            var level = levels.Single(x => x.Key == reference.LevelKey);
            var included =
                reference.PointKey is not null
                || !level.IncludesLowerLevels
                || !string.IsNullOrWhiteSpace(level.LowerLevelExceptions)
                    ? new[] { level }
                    : levels.TakeWhile(x => x.Key != level.Key).Append(level).ToArray();
            foreach (var current in included)
            {
                var points = reference.PointKey is null
                    ? current.Points
                    : current.Points.Where(x => x.Key == reference.PointKey).ToArray();
                if (points.Count == 0)
                    Add(
                        reference with
                        {
                            LevelKey = current.Key,
                        },
                        skill.Revision.Content.Name
                            + ": "
                            + current.Label
                            + ". "
                            + current.Description
                            + " "
                            + current.LowerLevelExceptions
                    );
                foreach (var point in points)
                    Add(
                        reference with
                        {
                            LevelKey = current.Key,
                            PointKey = point.Key,
                        },
                        skill.Revision.Content.Name
                            + ": "
                            + current.Label
                            + ". "
                            + current.Description
                            + " "
                            + point.Description
                            + (point.RequiredXp is { } xp ? $" Required XP: {xp}." : "")
                    );
            }
        }

        if (result.Count == 0)
            result.Add(
                "agreed-work",
                new(
                    "agreed-work",
                    scope.Activities + "\nEvidence expected: " + scope.EvidenceExpectations,
                    null
                )
            );
        return result.Values.ToArray();
        void Add(ObjectiveRequirement reference, string description)
        {
            var key =
                $"{reference.SkillSlug}@{reference.Revision}/{reference.LevelKey}/{reference.PointKey ?? "level"}";
            result.TryAdd(key, new(key, description, reference));
        }
    }
}
