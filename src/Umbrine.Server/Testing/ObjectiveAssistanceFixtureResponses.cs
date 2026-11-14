using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.ObjectiveAssistance;

namespace Umbrine.Server.Testing;

// Development-only deterministic responses exercise the production graph, not model quality.
public static class ObjectiveAssistanceFixtureResponses
{
    public static bool IsObjectiveAssistance(IEnumerable<ChatMessage> messages)
    {
        var text = messages.LastOrDefault(x => x.Role == ChatRole.User)?.Text;
        return text?.Contains("\"assignmentVersion\"", StringComparison.Ordinal) == true
            && text.Contains("\"earlierFindings\"", StringComparison.Ordinal);
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var input = JsonSerializer.Deserialize<ObjectiveAssistanceInput>(
            messages.Last(x => x.Role == ChatRole.User).Text,
            JsonSerializerOptions.Web
        )!;
        var scope = input.Source.Scope;
        ObjectiveAssistanceProposal proposal;
        if (input.Kind == ObjectiveAssistanceKind.Objective)
            proposal = new(
                new(
                    scope.Title.Length > 0 ? scope.Title : "Practice reliable delivery",
                    input.Instruction.Contains("refine", StringComparison.OrdinalIgnoreCase)
                        ? "Practice rollback and record test output."
                        : "Plan and perform a practical exercise; document observations.",
                    scope.EvidenceExpectations.Length > 0
                        ? scope.EvidenceExpectations
                        : "Saved notes and reproducible test output.",
                    scope.DueOn,
                    scope.Requirements
                ),
                "",
                []
            );
        else
            proposal = new(
                null,
                input.Source.Description.Length > 0
                    ? input.Source.Description + " Written material requires human verification."
                    : "Saved notes describe progress. Practical evidence remains to be verified.",
                input
                    .Requirements.Select(x => new ObjectiveCoverageItem(
                        x.Key,
                        CoverageOutcome.NotEnoughInformation,
                        "The supplied written material does not verify practical work.",
                        [],
                        ["Can you demonstrate the practical result and explain the evidence?"]
                    ))
                    .ToArray()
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
}
