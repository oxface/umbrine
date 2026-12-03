using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Inference;
using Umbrine.Server.Testing;

namespace Umbrine.IntegrationTests;

public sealed class InferenceTestClients : IInferenceChatClients
{
    private int calls;
    public System.Collections.Concurrent.ConcurrentQueue<string?> Models { get; } = new();
    public System.Collections.Concurrent.ConcurrentQueue<ChatMessage[]> Requests { get; } = new();
    public System.Collections.Concurrent.ConcurrentQueue<string?> InterviewReportInstructions { get; } =
        new();
    public int Calls => Volatile.Read(ref calls);
    public bool IsAvailable => true;
    public Func<CancellationToken, Task>? BeforeResponse { get; set; }
    public Func<
        InterviewReportDraftInput,
        InterviewReportContent
    >? CreateInterviewReportProposal { get; set; }

    public Func<
        Umbrine.Hiring.Contracts.OpeningTypes.OpeningTypeProposal,
        Umbrine.Hiring.Contracts.OpeningTypes.OpeningTypeProposal
    >? TransformOpeningTypeProposal { get; set; }

    public Func<
        Umbrine.Growth.Contracts.GrowthPlanningProposal,
        Umbrine.Growth.Contracts.GrowthPlanningProposal
    >? TransformPlanningProposal { get; set; }

    public IChatClient Create(string model) => new Client(this);

    private sealed class Client(InferenceTestClients owner) : IChatClient
    {
        public async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default
        )
        {
            Interlocked.Increment(ref owner.calls);
            owner.Models.Enqueue(options?.ModelId);
            owner.Requests.Enqueue(messages.ToArray());
            if (owner.BeforeResponse is { } before)
                await before(cancellationToken);
            if (ChecklistDraftFixtureResponses.IsChecklistDraft(messages))
                return ChecklistDraftFixtureResponses.Respond(messages);
            if (HandbookDraftFixtureResponses.IsHandbookDraft(messages))
                return HandbookDraftFixtureResponses.Respond(messages);
            if (TimeEntryDraftFixtureResponses.IsTimeEntryDraft(messages))
                return TimeEntryDraftFixtureResponses.Respond(messages);
            if (PlanningDraftFixtureResponses.IsPlanning(messages))
                return PlanningDraftFixtureResponses.Respond(
                    messages,
                    owner.TransformPlanningProposal
                );
            if (PerformanceReviewFixtureResponses.IsReview(messages))
                return PerformanceReviewFixtureResponses.Respond(messages);
            if (ObjectiveAssistanceFixtureResponses.IsObjectiveAssistance(messages))
                return ObjectiveAssistanceFixtureResponses.Respond(messages);
            if (TextFormattingFixtureResponses.IsFormatting(messages))
                return TextFormattingFixtureResponses.Respond(messages);
            if (InterviewPreparationFixtureResponses.IsPreparation(messages))
                return InterviewPreparationFixtureResponses.Respond(messages);
            if (InterviewReportFixtureResponses.IsReport(messages))
            {
                owner.InterviewReportInstructions.Enqueue(options?.Instructions);
                if (owner.CreateInterviewReportProposal is not { } create)
                    return InterviewReportFixtureResponses.Respond(messages);
                var report = JsonSerializer.Deserialize<InterviewReportDraftInput>(
                    messages.Last(x => x.Role == ChatRole.User).Text,
                    JsonSerializerOptions.Web
                )!;
                return new ChatResponse(
                    new ChatMessage(
                        ChatRole.Assistant,
                        JsonSerializer.Serialize(create(report), JsonSerializerOptions.Web)
                    )
                )
                {
                    FinishReason = ChatFinishReason.Stop,
                };
            }

            if (CandidateBriefFixtureResponses.IsBrief(messages))
                return CandidateBriefFixtureResponses.Respond(messages);
            if (OpeningBlueprintFixtureResponses.IsBlueprint(messages))
                return OpeningBlueprintFixtureResponses.Respond(messages);
            if (Umbrine.Server.Testing.InterviewContentFixtureResponses.IsContent(messages))
                return Umbrine.Server.Testing.InterviewContentFixtureResponses.Respond(messages);
            if (Umbrine.Server.Testing.OpeningFixtureResponses.IsOpening(messages))
                return Umbrine.Server.Testing.OpeningFixtureResponses.Respond(messages);
            if (options?.Tools?.Count > 0)
            {
                return Umbrine.Server.Testing.OpeningTypeFixtureResponses.Respond(
                    messages,
                    owner.TransformOpeningTypeProposal
                );
            }

            var input = JsonSerializer.Deserialize<CriterionDraftInput>(
                messages.Last(x => x.Role == ChatRole.User).Text,
                JsonSerializerOptions.Web
            )!;
            if (Umbrine.Server.Testing.AuthoringFixturePlans.ReadCriterion(input) is { } fixture)
                return fixture;
            if (input.Notes.StartsWith('{'))
                return new ChatResponse(new ChatMessage(ChatRole.Assistant, input.Notes))
                {
                    FinishReason = ChatFinishReason.Stop,
                };
            var draft = new CriterionDraft(
                "Proposed name",
                input.Feedback.Contains("error", StringComparison.OrdinalIgnoreCase)
                    ? "HTTP APIs with error handling."
                    : "HTTP API design.",
                input
                    .RatingScale!.Select(x => new RubricLevelDraft(
                        x.Key,
                        x.Label,
                        "Observable " + x.Label + " behavior."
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
            return new ChatResponse(
                new ChatMessage(
                    ChatRole.Assistant,
                    JsonSerializer.Serialize(draft, JsonSerializerOptions.Web)
                )
            )
            {
                FinishReason = ChatFinishReason.Stop,
            };
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default
        )
        {
            foreach (
                var update in (
                    await GetResponseAsync(messages, options, cancellationToken)
                ).ToChatResponseUpdates()
            )
                yield return update;
        }

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceKey is null && serviceType == typeof(ChatClientMetadata)
                ? new ChatClientMetadata("fixture", defaultModelId: "fixture-deployment")
                : null;

        public void Dispose() { }
    }
}
