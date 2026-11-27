using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Roadmaps;

internal static class RoadmapProjections
{
    internal static RoadmapDetail ToDetail(this Roadmap roadmap) =>
        new(
            roadmap.Id,
            roadmap.Version,
            new(
                roadmap.Content.TargetProfile,
                roadmap.Content.StartsOn,
                roadmap.Content.EndsOn,
                roadmap.Content.NextReviewOn,
                roadmap.Content.Notes,
                roadmap.Content.Baselines.ToArray()
            ),
            roadmap.Title,
            roadmap.State,
            roadmap.CreatedAt,
            roadmap.ClosedAt
        );

    internal static RoadmapObjectiveDetail ToDetail(this RoadmapObjective objective) =>
        new(
            objective.Slug,
            objective.Version,
            objective.State,
            new(
                objective.Content.Title,
                objective.Content.Activities,
                objective.Content.EvidenceExpectations,
                objective.Content.DueOn,
                objective.Content.Requirements.ToArray(),
                objective
                    .Content.Progress.Select(entry => new RoadmapProgressEntry(
                        entry.Key,
                        entry.RecordedOn,
                        entry.Notes,
                        entry.Evidence.ToArray()
                    ))
                    .ToArray()
            ),
            objective.CompletedAt,
            objective.CompletionDescription,
            objective.CancellationReason,
            objective.RoadmapId,
            objective.PendingCancellationId
        );
}
