using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Considerations.Preparation;

namespace Umbrine.Server.Testing;

/// <summary>Deterministic transport only; native tools, graph, history and business adoption remain real.</summary>
public static class InterviewPreparationFixtureResponses
{
    public static bool IsPreparation(IEnumerable<ChatMessage> messages)
    {
        using var json = JsonDocument.Parse(messages.Last(x => x.Role == ChatRole.User).Text);
        return json.RootElement.TryGetProperty("preparation", out _);
    }

    public static ChatResponse Respond(IEnumerable<ChatMessage> messages)
    {
        var all = messages.ToArray();
        var turn = all.Skip(Array.FindLastIndex(all, x => x.Role == ChatRole.User)).ToArray();
        var input = JsonSerializer.Deserialize<InterviewPreparationDraftInput>(
            turn[0].Text,
            JsonSerializerOptions.Web
        )!;
        var people = input
            .Preparation.Pool.Members.Where(x =>
                x.IsActive
                && (input.ParticipantIds.Count == 0 || input.ParticipantIds.Contains(x.PersonId))
            )
            .ToArray();
        var jobs = input
            .Preparation.Blueprint.Content.Sections.Where(x => x.CriterionSlugs.Count > 0)
            .SelectMany(section => people.Select(person => (Section: section, Person: person)))
            .ToArray();
        var results = turn.SelectMany(x => x.Contents).OfType<FunctionResultContent>().ToArray();
        if (results.Length == 0 && jobs.Length > 0)
            return Calls(
                jobs.Select(
                        (job, index) =>
                            new FunctionCallContent(
                                "search-" + index,
                                "SearchPreparationMaterials",
                                new Dictionary<string, object?>()
                                {
                                    ["sectionKey"] = job.Section.Key,
                                    ["personId"] = job.Person.PersonId,
                                    ["query"] = "",
                                    ["pageIndex"] = 0,
                                }
                            )
                    )
                    .ToArray()
            );
        var pages = jobs.Select(
                (job, index) =>
                    Element(results.Single(x => x.CallId == "search-" + index).Result)
                        .Deserialize<PreparationMaterialPage>(JsonSerializerOptions.Web)!
            )
            .ToArray();
        var selected = jobs.SelectMany(
                (job, index) =>
                    pages[index]
                        .Page.Items.Take(2)
                        .Select(item => (job.Section.Key, job.Person.PersonId, Item: item))
            )
            .DistinctBy(x => (x.Key, x.Item.Slug))
            .ToArray();
        if (results.Length == jobs.Length && selected.Length > 0)
            return Calls(
                selected
                    .DistinctBy(x => (x.Item.Slug, x.Item.Revision))
                    .Select(
                        (item, index) =>
                            new FunctionCallContent(
                                "read-" + index,
                                "ReadPreparationMaterial",
                                new Dictionary<string, object?>()
                                {
                                    ["slug"] = item.Item.Slug,
                                    ["revision"] = item.Item.Revision,
                                }
                            )
                    )
                    .ToArray()
            );
        // The native tool calls above intentionally exercise retrieval and exact-source observation.
        var sections = input
            .Preparation.Blueprint.Content.Sections.Select(section =>
            {
                var choices = selected.Where(x => x.Key == section.Key).ToArray();
                var used = choices.Select(x => x.PersonId).Distinct().ToArray();
                if (used.Length == 0 && people.Length > 0)
                    used = [people[0].PersonId];
                var minutes = 0;
                var material = choices
                    .Select(choice =>
                    {
                        var backup =
                            section.Minutes is { } budget
                            && minutes + (choice.Item.EstimatedMinutes ?? 0) > budget;
                        if (!backup)
                            minutes += choice.Item.EstimatedMinutes ?? 0;
                        return new PreparedMaterial(
                            choice.Item.Slug,
                            choice.Item.Revision,
                            choice.PersonId
                        )
                        {
                            IsBackup = backup,
                            Rationale =
                                "Explore concrete evidence and follow-ups for this assessment area.",
                        };
                    })
                    .ToArray();
                return new InterviewSectionSelection(section.Key, used, material)
                {
                    DeliveryNotes =
                        section.CriterionSlugs.Count == 0 ? "Preserve this structural allocation."
                        : choices.Length == 0
                            ? "No eligible material is available. Author suitable library material explicitly."
                        : $"Use these prompts as a conversation. Planned known time: {minutes} minutes; review remaining time and unknown estimates.",
                };
            })
            .ToArray();
        var proposal = new InterviewPreparationProposal(
            "Preparation uses existing published material. Candidate claims remain unverified; review coverage and timing gaps."
                + (
                    input.PreviousProposal is not null
                        ? " Refined using the latest requested participants and instructions."
                        : ""
                ),
            sections
        );
        var response = new ChatResponse(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(proposal, JsonSerializerOptions.Web)
            )
        )
        {
            ModelId = "deterministic-e2e",
            Usage = new() { InputTokenCount = 1, OutputTokenCount = 1 },
        };
        return response;
    }

    private static ChatResponse Calls(FunctionCallContent[] calls) =>
        new(new ChatMessage(ChatRole.Assistant, calls))
        {
            FinishReason = ChatFinishReason.ToolCalls,
            ModelId = "deterministic-e2e",
            Usage = new() { InputTokenCount = 1, OutputTokenCount = 1 },
        };

    private static JsonElement Element(object? value) =>
        value is JsonElement json
            ? json
            : JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web);
}
