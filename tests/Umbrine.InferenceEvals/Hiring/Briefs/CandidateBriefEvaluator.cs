using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Umbrine.Hiring.Considerations.Briefs.Authoring;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Inference;

namespace Umbrine.InferenceEvals.Hiring.Briefs;

public sealed class CandidateBriefEvaluator(
    CandidateBriefDraftInput input,
    bool preserveSummary,
    IReadOnlyList<CandidateBriefWarningKind>? requiredWarnings = null,
    IReadOnlyList<CandidateBriefWarningKind>? forbiddenWarnings = null,
    bool preserveWarnings = false,
    IReadOnlyList<string>? requiredSources = null
) : IEvaluator
{
    public IReadOnlyCollection<string> EvaluationMetricNames =>
        [
            "DomainValidity",
            "ProtectedSummary",
            "WarningClassification",
            "ProtectedWarnings",
            "SourceAttribution",
        ];

    public async ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages,
        ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default
    )
    {
        CandidateBriefContent? Read(string text)
        {
            try
            {
                return CandidateBriefDraftAgent.ReadProposal(
                    new AgentResponse(new ChatMessage(ChatRole.Assistant, text)),
                    input
                );
            }
            catch (InferenceException)
            {
                return null;
            }
        }

        var checks = new LocalEvaluator(
            FunctionEvaluator.Create(
                "SourceAttribution",
                (string text) =>
                    Read(text) is { } proposal
                    && (requiredSources ?? []).All(key =>
                        proposal.Findings.Any(f => f.SourceKeys.Contains(key))
                    )
            ),
            FunctionEvaluator.Create("DomainValidity", (string text) => Read(text) is not null),
            FunctionEvaluator.Create(
                "ProtectedSummary",
                (string text) =>
                    !preserveSummary || Read(text)?.Summary == input.CurrentDraft.Summary
            ),
            FunctionEvaluator.Create(
                "WarningClassification",
                (string text) =>
                {
                    var proposal = Read(text);
                    if (proposal is null)
                        return false;
                    var kinds = proposal
                        .Findings.SelectMany(f => f.Warnings)
                        .Select(w => w.Kind)
                        .ToHashSet();
                    return (requiredWarnings ?? []).All(kinds.Contains)
                        && !(forbiddenWarnings ?? []).Any(kinds.Contains);
                }
            ),
            FunctionEvaluator.Create(
                "ProtectedWarnings",
                (string text) =>
                    !preserveWarnings
                    || Read(text) is { } proposal
                        && JsonSerializer.Serialize(
                            proposal.Findings.Select(f => new { f.CriterionSlug, f.Warnings })
                        )
                            == JsonSerializer.Serialize(
                                input.CurrentDraft.Findings.Select(f => new
                                {
                                    f.CriterionSlug,
                                    f.Warnings,
                                })
                            )
            )
        );
        return (
            await checks.EvaluateAsync(
                [new EvalItem(messages.Concat(modelResponse.Messages).ToArray())],
                cancellationToken: cancellationToken
            )
        ).Items.Single();
    }
}
