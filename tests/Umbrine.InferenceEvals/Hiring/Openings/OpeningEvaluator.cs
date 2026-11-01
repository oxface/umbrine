using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.Openings;

public sealed class OpeningEvaluator(
    OpeningSource source,
    IReadOnlyList<RatingScaleLevel>? scale = null,
    OpeningEvaluationCatalogue? catalogue = null
) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames => ["DomainValidity"];

    public ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        var passed = true;
        try
        {
            var proposal = new AgentResponse<OpeningProposal>(
                new AgentResponse(modelResponse.Messages),
                JsonSerializerOptions.Web
            ).Result;
            var selectedSource = proposal.Scope is null
                ? source
                : catalogue?.ResolveScope(proposal.Scope)
                    ?? throw new InferenceException(InferenceFailure.InvalidOutput);
            OpeningProposalRules.Validate(proposal, selectedSource, scale);
        }
        catch (Exception error)
            when (error is InferenceException or JsonException or InvalidOperationException)
        {
            passed = false;
        }

        return ValueTask.FromResult(
            new EvaluationResult(
                new BooleanMetric("DomainValidity", passed)
                {
                    Interpretation = new(
                        passed ? EvaluationRating.Good : EvaluationRating.Unacceptable,
                        !passed
                    ),
                }
            )
        );
    }
}
