using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Server.Testing;

// Fixture transport exercises the real authorized tools and graph, without inference calls.
public static class OpeningScopeFixtureResponses
{
    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var turn = messages.ToArray();
        turn = turn.Skip(Array.FindLastIndex(turn, x => x.Role == ChatRole.User)).ToArray();
        var input = JsonSerializer.Deserialize<OpeningDraftInput>(
            turn[0].Text,
            JsonSerializerOptions.Web
        )!;
        var results = turn.SelectMany(x => x.Contents).OfType<FunctionResultContent>().ToArray();
        if (results.Length == 0)
            return Call("SearchOpeningTypes", new() { ["query"] = "", ["pageIndex"] = 0 });
        var types = Element(results[0].Result)
            .Deserialize<PagedResult<OpeningTypeSummary>>(JsonSerializerOptions.Web)!;
        var offset = types.Items.Count > 0 ? 2 : 1;
        if (types.Items.Count > 0 && results.Length == 1)
            return Call(
                "ReadOpeningType",
                new() { ["slug"] = types.Items[0].Slug, ["revision"] = 0 }
            );
        var type =
            types.Items.Count > 0
                ? Element(results[1].Result)
                    .Deserialize<OpeningTypeCatalogueEntry>(JsonSerializerOptions.Web)
                : null;
        if (results.Length == offset)
            return Call("SearchCriteria", new() { ["query"] = "", ["pageIndex"] = 0 });
        var search = Element(results[offset].Result)
            .Deserialize<PagedResult<CriterionSummary>>(JsonSerializerOptions.Web)!;
        var selected = search
            .Items.Where(x => type?.Revision.Criteria.All(c => c.CriterionSlug != x.Slug) ?? true)
            .Take(5)
            .ToArray();
        if (results.Length <= offset + selected.Length)
            return Call(
                "ReadCriterion",
                new() { ["slug"] = selected[results.Length - offset - 1].Slug, ["revision"] = 0 }
            );
        var catalogue = results
            .Skip(offset + 1)
            .Take(selected.Length)
            .Select(x =>
                Element(x.Result).Deserialize<CriterionCatalogueEntry>(JsonSerializerOptions.Web)!
            )
            .ToArray();
        var additional = new List<OpeningAdditionalCriterionProposal>();
        foreach (var reference in input.CurrentDraft.AdditionalCriteria)
        {
            var existing = catalogue.Single(x => x.Slug == reference.CriterionSlug);
            var expectation = input.CurrentDraft.Requirements.SingleOrDefault(x =>
                x.CriterionSlug == existing.Slug
            );
            additional.Add(
                new(
                    Reuse(existing),
                    expectation?.TargetLevelKey,
                    expectation?.Priority,
                    expectation?.AssessmentNotes ?? ""
                )
            );
        }

        var match = input.Feedback.Contains(
            "reuse English instead",
            StringComparison.OrdinalIgnoreCase
        )
            ? catalogue.FirstOrDefault(x => x.Revision.Content.Name == "English")
            : catalogue.FirstOrDefault(x => x.Revision.Content.Name == "AI Engineering");
        if (match is not null)
        {
            if (additional.All(x => x.Criterion.CriterionSlug != match.Slug))
                additional.Add(
                    new(Reuse(match), null, OpeningPriority.High, "Develop AI-powered solutions.")
                );
        }
        else
        {
            additional.Add(
                new(
                    new(
                        "ai-engineering",
                        CriterionSuggestionAction.Create,
                        "AI Engineering",
                        "Developing AI-powered solutions is missing; AI-augmented development covers using tools instead.",
                        null,
                        null,
                        null,
                        new(
                            "AI Engineering",
                            "Develop, evaluate and operate AI-powered solutions.",
                            (input.RatingScale ?? [])
                                .Select(x => new RubricLevelDraft(
                                    x.Key,
                                    x.Label,
                                    $"Observable AI solution development at {x.Label} proficiency."
                                ))
                                .ToArray()
                        )
                    ),
                    null,
                    OpeningPriority.High,
                    "Develop AI-powered solutions."
                )
            );
        }

        var inherited =
            type?.Revision.Criteria.Select(x =>
                    input.CurrentDraft.Requirements.SingleOrDefault(r =>
                        r.CriterionSlug == x.CriterionSlug
                    ) ?? new OpeningRequirementDraft(x.CriterionSlug, null, null, "", false)
                )
                .Select(requirement => requirement with { RevisionOverride = null })
                .ToArray()
            ?? [];
        var proposal = new OpeningProposal(
            input.CurrentDraft.Name.Length > 0 ? input.CurrentDraft.Name : "AI engineer",
            "Build and evaluate AI-powered solutions.",
            inherited,
            new(
                type is null
                    ? null
                    : new(
                        type.Slug,
                        type.Revision.Number,
                        type.Version,
                        "Existing scope fits this Opening."
                    ),
                additional
            )
        );
        return new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(
                    AuthoringFixturePlans.Opening(proposal),
                    JsonSerializerOptions.Web
                )
            )
        )
        {
            FinishReason = ChatFinishReason.Stop,
        };
    }

    private static CriterionSuggestion Reuse(CriterionCatalogueEntry entry) =>
        new(
            entry.Slug,
            CriterionSuggestionAction.Reuse,
            entry.Revision.Content.Name,
            "Reuse equivalent catalogue coverage.",
            entry.Slug,
            entry.Revision.Number,
            entry.Version,
            null
        );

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
