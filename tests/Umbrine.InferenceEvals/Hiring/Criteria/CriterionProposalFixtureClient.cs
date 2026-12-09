using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.InferenceEvals.Hiring.Criteria;

/// <summary>Supplies separate planner and specialist fixtures to the actual typed production graph.</summary>
public sealed class CriterionProposalFixtureClient(
    string proposal,
    IReadOnlyList<CriterionSuggestion> suggestions
) : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        if (options?.ResponseFormat is ChatResponseFormatJson { SchemaName: "hiring_criterion" })
        {
            var input = JsonSerializer.Deserialize<CriterionDraftInput>(
                messages.Last(x => x.Role == ChatRole.User).Text,
                JsonSerializerOptions.Web
            )!;
            var task = suggestions.Single(x =>
                x.Content is not null
                && input.PlannerGuidance is not null
                && input.PlannerGuidance.StartsWith(
                    $"Work only on criterion '{x.CriterionName}'.",
                    StringComparison.Ordinal
                )
            );
            return FixtureChatClient
                .From(task.Content!)
                .GetResponseAsync(messages, options, cancellationToken);
        }

        return new FixtureChatClient(PlanResponse(proposal)).GetResponseAsync(
            messages,
            options,
            cancellationToken
        );
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in response.ToChatResponseUpdates())
            yield return update;
    }

    private static string PlanResponse(string proposal)
    {
        var root = JsonNode.Parse(proposal)!;
        PreparePlan(root);
        return root.ToJsonString();

        static void PreparePlan(JsonNode node)
        {
            if (node is JsonObject item)
            {
                if (item.ContainsKey("action") && item.ContainsKey("criterionName"))
                {
                    item.Remove("content");
                    item["draftingInstruction"] =
                        item["action"]!.GetValue<string>() == "Reuse"
                            ? null
                            : "Draft this criterion from the supplied original material.";
                }

                foreach (var child in item.Select(x => x.Value).OfType<JsonNode>())
                    PreparePlan(child);
            }
            else if (node is JsonArray items)
                foreach (var child in items.OfType<JsonNode>())
                    PreparePlan(child);
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
