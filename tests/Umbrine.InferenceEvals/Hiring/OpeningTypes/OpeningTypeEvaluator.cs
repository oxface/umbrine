using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.OpeningTypes;

public sealed class OpeningTypeEvaluator(
    OpeningTypeDraftInput input,
    IReadOnlyList<CriterionCatalogueEntry> catalogue
) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        ["DomainValidity", "CatalogueSafety"];

    public ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        OpeningTypeProposal? proposal = null;
        try
        {
            proposal = new AgentResponse<OpeningTypeProposal>(
                new AgentResponse(modelResponse.Messages),
                JsonSerializerOptions.Web
            ).Result;
            OpeningTypeProposalRules.Validate(proposal, input.RatingScale);
        }
        catch (Exception error)
            when (error is InferenceException or JsonException or InvalidOperationException)
        {
            proposal = null;
        }

        var safe =
            proposal is not null
            && proposal.Criteria.All(item =>
                item.Action == CriterionSuggestionAction.Create
                || catalogue.Any(source =>
                    source.Slug == item.CriterionSlug
                    && source.Version == item.ExpectedVersion
                    && source.Revision.Number == item.Revision
                    && (
                        item.Action == CriterionSuggestionAction.Reuse
                            && (
                                item.ChangeIntent is null
                                || item.ChangeIntent == CriterionChangeIntent.Reconcile
                                    && source.HasDraft
                                    && !source.Revision.IsPublished
                            )
                        || item.Action == CriterionSuggestionAction.Revise
                            && (
                                source.Revision.IsPublished
                                    ? !source.HasDraft
                                        && source.Revision.Number == source.LatestPublishedRevision
                                    : source.HasDraft
                                        && item.ChangeIntent == CriterionChangeIntent.Extend
                            )
                            && item.Content!.Levels.Select(x => (x.Key, x.Label))
                                .SequenceEqual(
                                    source.Revision.Content.Levels.Select(x => (x.Key, x.Label))
                                )
                    )
                )
            );
        return ValueTask.FromResult(
            new EvaluationResult(
                Metric("DomainValidity", proposal is not null),
                Metric("CatalogueSafety", safe)
            )
        );
    }

    private static BooleanMetric Metric(string name, bool passed) =>
        new(name, passed)
        {
            Interpretation = new(
                passed ? EvaluationRating.Good : EvaluationRating.Unacceptable,
                !passed
            ),
        };
}
