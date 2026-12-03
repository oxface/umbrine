using System.Text.Json;
using Gloaming.Agents.Workflows;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Checkpointing;
using Microsoft.Extensions.AI;
using Umbrine.Growth.ObjectiveAssistance;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.InterviewContent.Authoring;
using Umbrine.Inference.Authoring;
using Umbrine.InferenceEvals;
using Umbrine.InferenceTests.Growth;
using Umbrine.InferenceTests.Hiring.Criteria;

namespace Umbrine.InferenceTests;

public sealed partial class CheckpointCompatibilityTests
{
    private static readonly JsonSerializerOptions FixtureJson = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CriterionCheckpoint_RetainedContract_ResumesWithCurrentImplementation(
        bool refine
    )
    {
        using var client = FixtureChatClient.From(CriterionExamples.Draft);
        var events = await ResumeAsync<
            CriterionReviewRequest,
            AuthoringReviewResponse<CriterionDraftInput>
        >(
            "criterion-v9.json",
            CriterionAuthoringWorkflow.CheckpointVersion,
            CriterionAuthoringWorkflow.Build(client, "offline-fixture"),
            refine
                ? new(
                    AuthoringReviewDecision.Refine,
                    new("Assess HTTP APIs", CriterionExamples.Draft, "Keep the complete rubric.")
                )
                : new(AuthoringReviewDecision.Accept)
        );
        if (refine)
        {
            Assert.Single(events.OfType<RequestInfoEvent>());
            Assert.Contains(
                Assert.Single(client.Requests),
                message => message.Role == ChatRole.Assistant
            );
        }
        else
        {
            var result = Assert.IsType<AuthoringReviewOutcome<CriterionDraft>>(
                Assert.Single(events.OfType<WorkflowOutputEvent>()).Data
            );
            Assert.True(result.Accepted);
            Assert.Equal(CriterionExamples.Draft.Description, result.Proposal!.Description);
            Assert.Empty(client.Requests);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterviewContentBatchCheckpoint_RetainedContract_ResumesWithCurrentImplementation(
        bool refine
    )
    {
        using var client = FixtureChatClient.From(BatchProposal);
        var events = await ResumeAsync<
            InterviewContentBatchReviewRequest,
            AuthoringReviewResponse<InterviewContentBatchInput>
        >(
            "interview-content-batch-v3.json",
            InterviewContentBatchWorkflow.CheckpointVersion,
            InterviewContentBatchWorkflow.Build(client, "offline-fixture"),
            refine
                ? new(
                    AuthoringReviewDecision.Refine,
                    BatchInput with
                    {
                        Feedback = "Keep the complete question.",
                    }
                )
                : new(AuthoringReviewDecision.Accept)
        );
        if (refine)
        {
            Assert.Single(events.OfType<RequestInfoEvent>());
            Assert.Contains(
                Assert.Single(client.Requests),
                message => message.Role == ChatRole.Assistant
            );
        }
        else
        {
            var result = Assert.IsType<AuthoringReviewOutcome<InterviewContentBatchProposal>>(
                Assert.Single(events.OfType<WorkflowOutputEvent>()).Data
            );
            Assert.True(result.Accepted);
            Assert.Equal(
                BatchProposal.Items[0].Text.Prompt,
                Assert.Single(result.Proposal!.Items).Text.Prompt
            );
            Assert.Empty(client.Requests);
        }
    }

    // Explicit maintenance command: ordinary test runs must never regenerate their own baseline.
    [Fact(Explicit = true)]
    public async Task AuthoringCheckpoints_ExplicitCapture_WritesNativeReviewFixtures()
    {
        var output =
            Environment.GetEnvironmentVariable("UMBRINE_CHECKPOINT_FIXTURE_OUTPUT")
            ?? throw new InvalidOperationException(
                "Set UMBRINE_CHECKPOINT_FIXTURE_OUTPUT to the intended fixture directory."
            );
        Directory.CreateDirectory(output);
        using var criterion = FixtureChatClient.From(CriterionExamples.Draft);
        await CaptureAsync(
            "criterion-v9.json",
            output,
            CriterionAuthoringWorkflow.CheckpointVersion,
            CriterionAuthoringWorkflow.Build(criterion, "offline-fixture"),
            new CriterionDraftInput("Assess HTTP APIs", null, "Draft a complete rubric.")
        );
        using var batch = FixtureChatClient.From(BatchProposal);
        await CaptureAsync(
            "interview-content-batch-v3.json",
            output,
            InterviewContentBatchWorkflow.CheckpointVersion,
            InterviewContentBatchWorkflow.Build(batch, "offline-fixture"),
            BatchInput
        );
        using var growth = FixtureChatClient.From(ObjectiveAssistanceExamples.Proposal);
        await CaptureAsync(
            "growth-objective-assistance-v1.json",
            output,
            ObjectiveAssistanceWorkflow.Version,
            BuildGrowthWorkflow(growth),
            ObjectiveAssistanceExamples.Input
        );
    }

    [Theory]
    [InlineData("apply")]
    [InlineData("refine")]
    [InlineData("discard")]
    public async Task Unit_GrowthRetainedCheckpoint_PreservesReviewAndHistory(string decision)
    {
        using var client = FixtureChatClient.From(ObjectiveAssistanceExamples.Proposal);
        var action = decision switch
        {
            "apply" => ObjectiveAssistanceDecision.Apply,
            "refine" => ObjectiveAssistanceDecision.Refine,
            "discard" => ObjectiveAssistanceDecision.Discard,
            _ => throw new ArgumentException("Unknown fixture decision.", nameof(decision)),
        };
        var events = await ResumeAsync<ObjectiveAssistanceReview, ObjectiveAssistanceResponse>(
            "growth-objective-assistance-v1.json",
            ObjectiveAssistanceWorkflow.Version,
            BuildGrowthWorkflow(client),
            new(
                action,
                action == ObjectiveAssistanceDecision.Refine
                    ? ObjectiveAssistanceExamples.Input with
                    {
                        Instruction = "Keep the practical gap.",
                    }
                    : null
            )
        );
        if (action == ObjectiveAssistanceDecision.Refine)
        {
            Assert.Single(events.OfType<RequestInfoEvent>());
            var messages = Assert.Single(client.Requests);
            Assert.Contains(messages, message => message.Role == ChatRole.Assistant);
            Assert.Contains(
                messages,
                message =>
                    message.Text.Contains("Keep the practical gap.", StringComparison.Ordinal)
            );
        }
        else
        {
            var outcome = Assert.IsType<ObjectiveAssistanceOutcome>(
                Assert.Single(events.OfType<WorkflowOutputEvent>()).Data
            );
            Assert.Equal(action == ObjectiveAssistanceDecision.Apply, outcome.Applied);
            Assert.Empty(client.Requests);
        }
    }

    private static Workflow BuildGrowthWorkflow(IChatClient client) =>
        ObjectiveAssistanceWorkflow.Build(
            client,
            "offline-fixture",
            AgentHistoryPolicy.CreateInMemoryProvider()
        );

    private static async Task<IReadOnlyList<WorkflowEvent>> ResumeAsync<TRequest, TResponse>(
        string filename,
        string checkpointVersion,
        Workflow graph,
        TResponse decision
    )
        where TResponse : class
    {
        var fixture = JsonSerializer.Deserialize<RetainedCheckpoint>(
            await File.ReadAllTextAsync(
                Path.Combine(AppContext.BaseDirectory, "Fixtures", "Checkpoints", filename),
                Token
            ),
            JsonSerializerOptions.Web
        )!;
        Assert.Equal(fixture.CheckpointVersion, checkpointVersion);
        var directory = Path.Combine(Path.GetTempPath(), "umbrine-checkpoint-" + Guid.NewGuid());
        try
        {
            using var store = new FileSystemJsonCheckpointStore(new DirectoryInfo(directory));
            var head = await store.CreateCheckpointAsync(fixture.SessionId, fixture.State);
            return await NativeWorkflowExecution.ResumeAsync<TRequest, TResponse>(
                graph,
                head,
                NativeWorkflowExecution.Checkpoints(store),
                fixture.RequestId,
                decision,
                cancellationToken: Token
            );
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static async Task CaptureAsync<TInput>(
        string filename,
        string output,
        string checkpointVersion,
        Workflow graph,
        TInput input
    )
        where TInput : notnull
    {
        if (File.Exists(Path.Combine(output, filename)))
            throw new InvalidOperationException(
                "Retained compatibility fixtures must not be overwritten. Capture a new contract in a new directory."
            );

        var directory = Path.Combine(
            Path.GetTempPath(),
            "umbrine-checkpoint-capture-" + Guid.NewGuid()
        );
        try
        {
            using var store = new FileSystemJsonCheckpointStore(new DirectoryInfo(directory));
            var events = await NativeWorkflowExecution.StartAsync(
                graph,
                input,
                NativeWorkflowExecution.Checkpoints(store),
                cancellationToken: Token
            );
            var request = Assert.Single(events.OfType<RequestInfoEvent>()).Request;
            var head = events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo!.Checkpoint!;
            var state = await store.RetrieveCheckpointAsync(head.SessionId, head);
            var fixture = new RetainedCheckpoint(
                checkpointVersion,
                head.SessionId,
                request.RequestId,
                state
            );
            await File.WriteAllTextAsync(
                Path.Combine(output, filename),
                JsonSerializer.Serialize(fixture, FixtureJson) + "\n",
                Token
            );
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static InterviewContentBatchInput BatchInput =>
        new(
            "Reusable HTTP API discussion.",
            InterviewContentKind.Question,
            1,
            [new("http", 1, true, CriterionExamples.Draft, [])],
            "Draft one question.",
            new([], [])
        );

    private static InterviewContentBatchProposal BatchProposal =>
        new([
            new(
                new(
                    "HTTP retries",
                    "How do you handle concurrent retries?",
                    "Idempotency and transactions",
                    "Explains atomic deduplication.",
                    "Assumes retries cannot race.",
                    "What if the response is lost?"
                ),
                [
                    new(
                        "http",
                        1,
                        [
                            new(
                                "good",
                                "Explains atomic request handling.",
                                "How would you verify it?"
                            ),
                        ]
                    ),
                ]
            ),
        ]);

    private sealed record RetainedCheckpoint(
        string CheckpointVersion,
        string SessionId,
        string RequestId,
        JsonElement State
    );
}
