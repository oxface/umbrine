using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Server.Testing;

// Credential-free E2E transport. Native MAF invokes the actual authorized catalogue tools.
public static class OpeningTypeFixtureResponses
{
    public static ChatResponse Respond(
        IEnumerable<ChatMessage> messages,
        Func<OpeningTypeProposal, OpeningTypeProposal>? transform = null
    )
    {
        var turn = messages.ToArray();
        turn = turn.Skip(Array.FindLastIndex(turn, x => x.Role == ChatRole.User)).ToArray();
        var input = JsonSerializer.Deserialize<OpeningTypeDraftInput>(
            turn[0].Text,
            JsonSerializerOptions.Web
        )!;
        var results = turn.SelectMany(x => x.Contents).OfType<FunctionResultContent>().ToArray();
        if (results.Length == 0)
            return Call("SearchCriteria", new() { ["query"] = "", ["pageIndex"] = 0 });

        var search = Element(results[0].Result)
            .Deserialize<PagedResult<CriterionSummary>>(JsonSerializerOptions.Web)!;
        var targets = search.Items.Take(3).ToArray();
        if (results.Length <= targets.Length)
            return Call(
                "ReadCriterion",
                new() { ["slug"] = targets[results.Length - 1].Slug, ["revision"] = 0 }
            );

        var sources = results
            .Skip(1)
            .Take(targets.Length)
            .Select(x =>
                Element(x.Result).Deserialize<CriterionCatalogueEntry>(JsonSerializerOptions.Web)!
            )
            .ToArray();
        var choices = sources
            .Select(x =>
            {
                var extend = input.Feedback.Contains("extend", StringComparison.OrdinalIgnoreCase);
                var revise =
                    extend
                    || input.Feedback.Contains("revise", StringComparison.OrdinalIgnoreCase)
                        && !x.HasDraft;
                return new CriterionSuggestion(
                    x.Slug,
                    revise ? CriterionSuggestionAction.Revise : CriterionSuggestionAction.Reuse,
                    string.IsNullOrWhiteSpace(x.Revision.Content.Name)
                        ? "Untitled criterion"
                        : x.Revision.Content.Name,
                    extend
                            ? "Add source detail while preserving existing requirements and level meanings."
                        : revise ? "Revise the existing published rubric."
                        : "Reuse the matching catalogue criterion unchanged.",
                    x.Slug,
                    x.Revision.Number,
                    x.Version,
                    revise
                        ? x.Revision.Content with
                        {
                            Description = extend
                                ? x.Revision.Content.Description + " Additional source detail."
                                : "Reconciled observable engineering behavior.",
                        }
                        : null,
                    extend ? CriterionChangeIntent.Extend : null
                );
            })
            .ToList();
        if (input.PreviousProposal is not null)
            foreach (
                var previous in input.PreviousProposal.Criteria.Where(x =>
                    x.Action == CriterionSuggestionAction.Create
                )
            )
                choices.Add(previous);
        if (
            choices.Count == 0
            || input.PreviousProposal is null
                && !input.Feedback.Contains("reuse only", StringComparison.OrdinalIgnoreCase)
        )
            choices.Add(
                new(
                    "new-practice",
                    CriterionSuggestionAction.Create,
                    "Engineering practice",
                    "Additional requested assessment scope.",
                    null,
                    null,
                    null,
                    new(
                        "Engineering practice",
                        "Apply practical engineering judgment.",
                        input
                            .RatingScale.Select(x => new RubricLevelDraft(
                                x.Key,
                                x.Label,
                                "Observable behavior at " + x.Label
                            ))
                            .ToArray()
                    )
                )
            );
        var proposal = new OpeningTypeProposal(
            input.CurrentDraft.Name.Length > 0 ? input.CurrentDraft.Name : "Software engineering",
            input.Feedback.Contains("error", StringComparison.OrdinalIgnoreCase)
                ? "Engineering with explicit error handling."
                : "Reusable engineering assessment scope.",
            choices
        );
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(
                    AuthoringFixturePlans.OpeningType(transform?.Invoke(proposal) ?? proposal),
                    JsonSerializerOptions.Web
                )
            )
        )
        {
            FinishReason = ChatFinishReason.Stop,
        };
    }

    private static JsonElement Element(object? value) =>
        value is JsonElement element
            ? element
            : JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web);

    private static ChatResponse Call(string name, Dictionary<string, object?> arguments) =>
        new(
            new ChatMessage(
                ChatRole.Assistant,
                [new FunctionCallContent(Guid.NewGuid().ToString("N"), name, arguments)]
            )
        )
        {
            FinishReason = ChatFinishReason.ToolCalls,
        };
}
