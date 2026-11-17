using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.PerformanceReviews.Assistance;

namespace Umbrine.Server.Testing;

// Deterministic development/test responses exercise the production MAF graph, never model quality.
public static class PerformanceReviewFixtureResponses
{
    public static bool IsReview(IEnumerable<ChatMessage> messages)
    {
        var text = messages.LastOrDefault(x => x.Role == ChatRole.User)?.Text;
        return text?.Contains("\"catalogue\"", StringComparison.Ordinal) == true
            && text.Contains("\"participantId\"", StringComparison.Ordinal)
            && text.Contains("\"review\"", StringComparison.Ordinal);
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var input = JsonSerializer.Deserialize<ReviewDraftInput>(
            messages.Last(x => x.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        if (ReviewCoverageSources.IsCoverage(input.Kind))
            return new(
                new ChatMessage(
                    ChatRole.Assistant,
                    JsonSerializer.Serialize(Coverage(input), JsonSerializerOptions.Web)
                )
            )
            {
                FinishReason = ChatFinishReason.Stop,
                ModelId = "e2e-fixture",
            };
        var contribution =
            input.Kind == ReviewAssistanceKind.Consolidation
                ? input.Review.Consolidation?.Content
                : input
                    .Review.Contributions.SingleOrDefault(x =>
                        x.ParticipantId == input.ParticipantId && x.SubmittedAt == null
                    )
                    ?.Content;
        var proposal =
            input.Kind == ReviewAssistanceKind.Preparation
                ? new ReviewDraftProposal(
                    input.Review.Preparation with
                    {
                        Reason =
                            "Review progress using the agreed scope; verify participant availability.",
                    },
                    null,
                    ["Have the participants confirmed availability?"]
                )
                : new(
                    null,
                    Draft(input, contribution),
                    ["Which observations need independent verification?"]
                );
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(proposal, JsonSerializerOptions.Web)
            )
        )
        {
            FinishReason = ChatFinishReason.Stop,
            ModelId = "e2e-fixture",
        };
    }

    private static ReviewDraftProposal Coverage(ReviewDraftInput input)
    {
        var source = input.Coverage!;
        var citations = source
            .Material.Select(item => new ReviewCoverageCitation(
                item.Key,
                item.Text[..Math.Min(item.Text.Length, 300)]
            ))
            .ToArray();
        return new(
            null,
            null,
            [],
            new(
                "Written material needs independent verification; experience calculations remain advisory until PPR approval.",
                source
                    .Requirements.Select(requirement => new RequirementCoverage(
                        requirement.Key,
                        CoverageOutcome.NotEnoughInformation,
                        "Check the supplied account and practical evidence against this requirement.",
                        source
                            .Material.Where(item =>
                                item.SkillSlug == ""
                                || item.SkillSlug == requirement.Reference?.SkillSlug
                            )
                            .Select(item => item.Key)
                            .Take(1)
                            .ToArray(),
                        ["Which observed work demonstrates this requirement?"]
                    ))
                    .ToArray(),
                citations
            )
        );
    }

    private static ReviewContributionContent Draft(
        ReviewDraftInput input,
        ReviewContributionContent? existing
    )
    {
        var findings = input
            .Review.Skills.Select(scope =>
            {
                var saved = existing?.Skills.SingleOrDefault(x => x.SkillSlug == scope.SkillSlug);
                if (saved is { Narrative.Length: > 0 })
                    return saved with { LevelDecision = ReviewLevelDecision.Retain };
                var observations = input
                    .Review.Contributions.Where(x => x.SubmittedAt != null)
                    .SelectMany(x => x.Content.Skills)
                    .Where(x =>
                        x.SkillSlug == scope.SkillSlug
                        && x.Outcome != ReviewFindingOutcome.NotAssessed
                    )
                    .ToArray();
                if (
                    observations.Length > 0
                    && observations.Select(x => (x.Outcome, x.LevelKey)).Distinct().Count() == 1
                )
                    return new ReviewSkillFinding(
                        scope.SkillSlug,
                        observations[0].Outcome,
                        observations[0].LevelKey,
                        string.Join("\n\n", observations.Select(x => x.Narrative).Distinct()),
                        observations.SelectMany(x => x.AssessedPointKeys).Distinct().ToArray(),
                        "",
                        ReviewLevelDecision.Retain
                    );
                var sources = input
                    .Review.Sources.Where(x =>
                        x.SkillSlug == scope.SkillSlug && x.Revision == scope.Revision
                    )
                    .ToArray();
                var narrative =
                    observations.Length > 0
                        ? "The submitted assessments disagree. "
                            + string.Join("\n", observations.Select(x => x.Narrative))
                        : string.Join(
                            "\n\n",
                            sources
                                .Select(x => x.Description)
                                .Where(x => !string.IsNullOrWhiteSpace(x))
                        );
                return new ReviewSkillFinding(
                    scope.SkillSlug,
                    ReviewFindingOutcome.NotAssessed,
                    null,
                    narrative,
                    [],
                    observations.Length > 0
                        ? "Resolve the conflicting observations before confirming this skill."
                        : "A current human assessment is needed for this skill.",
                    ReviewLevelDecision.Retain
                );
            })
            .ToArray();
        return new(
            findings,
            (
                string.IsNullOrWhiteSpace(existing?.OverallConclusion)
                    ? ""
                    : existing.OverallConclusion + "\n\n"
            )
                + $"The review covers {findings.Length} skills: {findings.Count(x => x.Outcome == ReviewFindingOutcome.Demonstrated)} demonstrated and {findings.Count(x => x.Outcome == ReviewFindingOutcome.NotAssessed)} requiring assessment or follow-up.\n\n"
                + string.Join(
                    "\n\n",
                    input
                        .Review.Contributions.Where(x => x.SubmittedAt != null)
                        .Select(x => x.Content.OverallConclusion)
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct()
                )
        );
    }
}
