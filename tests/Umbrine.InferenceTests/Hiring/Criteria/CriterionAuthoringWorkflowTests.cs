using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Checkpointing;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Authoring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.InferenceEvals;
using Umbrine.InferenceEvals.Hiring.Criteria;

namespace Umbrine.InferenceTests.Hiring.Criteria;

public sealed class CriterionAuthoringWorkflowTests
{
    [Fact]
    public async Task CriterionAuthoringWorkflow_RestoreRefineAndAccept_PreservesHistoryAndAvoidsRepeatedInference()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "umbrine-criterion-recovery-" + Guid.NewGuid()
        );
        var token = TestContext.Current.CancellationToken;
        CheckpointInfo? checkpoint = null;
        string? requestId = null;
        var refined = CriterionExamples.Draft with
        {
            Description = "Design HTTP APIs with error handling.",
        };
        try
        {
            await RunStageAsync(null, CriterionExamples.Draft, expectedCalls: 1);
            await RunStageAsync(
                new(
                    AuthoringReviewDecision.Refine,
                    new("Assess HTTP APIs", CriterionExamples.Draft, "Mention error handling.")
                ),
                refined,
                expectedCalls: 1
            );
            await RunStageAsync(new(AuthoringReviewDecision.Accept), refined, expectedCalls: 0);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }

        async Task RunStageAsync(
            AuthoringReviewResponse<CriterionDraftInput>? decision,
            CriterionDraft proposal,
            int expectedCalls
        )
        {
            // Each stage reconstructs our graph, agent, manager and native store from disk.
            using var client = FixtureChatClient.From(proposal);
            var workflow = CriterionAuthoringWorkflow.Build(client, "offline-fixture");
            using var store = new FileSystemJsonCheckpointStore(new DirectoryInfo(directory));
            var manager = CheckpointManager.CreateJson(
                store,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)
                {
                    TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
                    AllowOutOfOrderMetadataProperties = true,
                }
            );
            await using var run = checkpoint is null
                ? await InProcessExecution.RunStreamingAsync(
                    workflow,
                    new CriterionDraftInput("Assess HTTP APIs", null, ""),
                    manager,
                    cancellationToken: token
                )
                : await InProcessExecution.ResumeStreamingAsync(
                    workflow,
                    checkpoint,
                    manager,
                    cancellationToken: token
                );
            var events = await DrainAsync(run, token);
            var request = events.OfType<RequestInfoEvent>().Single().Request;
            if (checkpoint is not null)
            {
                Assert.Equal(requestId, request.RequestId);
                Assert.Empty(client.Requests);
            }

            if (decision is not null)
            {
                await run.SendResponseAsync(request.CreateResponse(decision));
                events = await DrainAsync(run, token);
            }

            Assert.Equal(expectedCalls, client.Requests.Count);
            if (decision?.Decision == AuthoringReviewDecision.Accept)
            {
                var outcome = Assert.IsType<AuthoringReviewOutcome<CriterionDraft>>(
                    events.OfType<WorkflowOutputEvent>().Single().Data
                );
                Assert.True(outcome.Accepted);
                Assert.Equal(refined.Description, outcome.Proposal?.Description);
                return;
            }

            request = events.OfType<RequestInfoEvent>().Single().Request;
            requestId = request.RequestId;
            checkpoint = events.OfType<SuperStepCompletedEvent>().Last().CompletionInfo!.Checkpoint;
            Assert.NotNull(checkpoint);
            if (decision?.Decision == AuthoringReviewDecision.Refine)
                Assert.Contains(
                    Assert.Single(client.Requests),
                    message => message.Role == ChatRole.Assistant
                );
        }
    }

    private static async Task<List<WorkflowEvent>> DrainAsync(
        StreamingRun run,
        CancellationToken token
    )
    {
        var events = new List<WorkflowEvent>();
        await foreach (var item in run.WatchStreamAsync(blockOnPendingRequest: false, token))
        {
            Assert.IsNotType<WorkflowErrorEvent>(item);
            Assert.IsNotType<ExecutorFailedEvent>(item);
            events.Add(item);
        }

        return events;
    }
}
