using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria.Authoring;

namespace Umbrine.Server.Testing;

// Only selected explicitly in Development by the disposable E2E AppHost. No credentials.
internal sealed class DeterministicHiringClient : IHiringChatClientFactory
{
    public bool IsAvailable => true;

    public IChatClient Create(string model) => new Client();

    private sealed class Client : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (HandbookDraftFixtureResponses.IsHandbookDraft(messages))
                return Task.FromResult(HandbookDraftFixtureResponses.Respond(messages));
            if (ChecklistDraftFixtureResponses.IsChecklistDraft(messages))
                return Task.FromResult(ChecklistDraftFixtureResponses.Respond(messages));
            if (TimeEntryDraftFixtureResponses.IsTimeEntryDraft(messages))
                return Task.FromResult(TimeEntryDraftFixtureResponses.Respond(messages));
            if (PlanningDraftFixtureResponses.IsPlanning(messages))
                return Task.FromResult(PlanningDraftFixtureResponses.Respond(messages));
            if (PerformanceReviewFixtureResponses.IsReview(messages))
                return Task.FromResult(PerformanceReviewFixtureResponses.Respond(messages));
            if (ObjectiveAssistanceFixtureResponses.IsObjectiveAssistance(messages))
                return Task.FromResult(ObjectiveAssistanceFixtureResponses.Respond(messages));
            if (TextFormattingFixtureResponses.IsFormatting(messages))
                return Task.FromResult(TextFormattingFixtureResponses.Respond(messages));
            if (InterviewPreparationFixtureResponses.IsPreparation(messages))
                return Task.FromResult(InterviewPreparationFixtureResponses.Respond(messages));
            if (InterviewReportFixtureResponses.IsReport(messages))
                return Task.FromResult(InterviewReportFixtureResponses.Respond(messages));
            if (CandidateBriefFixtureResponses.IsBrief(messages))
                return Task.FromResult(CandidateBriefFixtureResponses.Respond(messages));
            if (OpeningBlueprintFixtureResponses.IsBlueprint(messages))
                return Task.FromResult(OpeningBlueprintFixtureResponses.Respond(messages));
            if (Umbrine.Server.Testing.InterviewContentFixtureResponses.IsContent(messages))
                return Task.FromResult(
                    Umbrine.Server.Testing.InterviewContentFixtureResponses.Respond(messages)
                );
            if (Umbrine.Server.Testing.OpeningFixtureResponses.IsOpening(messages))
                return Task.FromResult(
                    Umbrine.Server.Testing.OpeningFixtureResponses.Respond(messages)
                );
            if (options?.Tools?.Count > 0)
                return Task.FromResult(OpeningTypeFixtureResponses.Respond(messages));
            var input = JsonSerializer.Deserialize<CriterionDraftInput>(
                messages.Last(x => x.Role == ChatRole.User).Text,
                JsonSerializerOptions.Web
            )!;
            if (input.Feedback == "Simulate a provider outage for Operator review.")
                throw new InvalidOperationException("Disposable inference provider failure.");

            if (AuthoringFixturePlans.ReadCriterion(input) is { } fixture)
                return Task.FromResult(fixture);
            if (input.Notes.StartsWith('{'))
                return Task.FromResult(
                    new ChatResponse(new ChatMessage(ChatRole.Assistant, input.Notes))
                    {
                        FinishReason = ChatFinishReason.Stop,
                    }
                );
            var draft = new CriterionDraft(
                input.CurrentDraft?.Name is { Length: > 0 } name ? name : "HTTP APIs",
                input.Feedback.Contains("error", StringComparison.OrdinalIgnoreCase)
                    ? "Design HTTP APIs with explicit error handling."
                    : "Design and maintain HTTP APIs.",
                input
                    .RatingScale!.Select(x => new RubricLevelDraft(
                        x.Key,
                        x.Label,
                        $"Observable HTTP API behavior at {x.Label} proficiency."
                    ))
                    .ToArray()
            );
            if (input.CurrentDraft is { } current)
                draft = input.Scope switch
                {
                    CriterionProposalScope.Description => current with
                    {
                        Description = draft.Description,
                    },
                    CriterionProposalScope.Rubric => current with { Levels = draft.Levels },
                    _ => draft,
                };
            return Task.FromResult(
                new ChatResponse(
                    new ChatMessage(
                        ChatRole.Assistant,
                        JsonSerializer.Serialize(draft, JsonSerializerOptions.Web)
                    )
                )
                {
                    ModelId = "e2e-fixture",
                    ResponseId = Guid.NewGuid().ToString("N"),
                    FinishReason = ChatFinishReason.Stop,
                }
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

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }
}
