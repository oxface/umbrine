using System.Text.Json;
using Microsoft.Agents.AI.Workflows;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.Inference;
using Umbrine.InferenceEvals;

namespace Umbrine.InferenceTests.Hiring.Criteria;

public sealed class CriterionDraftCeilingTests
{
    private const int Cap = 20;
    private static CancellationToken Token => TestContext.Current.CancellationToken;
    private static readonly RatingScaleLevel[] Scale = CriterionExamples
        .Draft.Levels.Select(x => new RatingScaleLevel(x.Key, x.Label))
        .ToArray();

    [Fact]
    public void Unit_RequestCeiling_AddsPlannerCallsAndSpecialistDrafts()
    {
        Assert.Equal(Cap, CriterionDraftBatchSteps.MaximumDrafts);
        Assert.Equal(32, Umbrine.Hiring.Openings.Authoring.OpeningDraftAgent.MaximumProviderCalls);
        Assert.Equal(
            32,
            Umbrine.Hiring.OpeningTypes.Authoring.OpeningTypeDraftAgent.MaximumProviderCalls
        );
    }

    [Fact]
    public void Unit_TaskPreparationWithTwentyDrafts_PreparesEveryTask()
    {
        var batch = Prepare(Cap);

        Assert.Equal(Cap, batch.Tasks.Count);
    }

    [Fact]
    public void Unit_TaskPreparationWithTwentyOneDrafts_RejectsBeforeAnyTaskRuns()
    {
        var error = Assert.Throws<InferenceException>(() => Prepare(Cap + 1));

        Assert.Equal(InferenceFailure.InvalidOutput, error.Failure);
    }

    [Fact]
    public void Unit_TaskPreparationWithReusedAndRetainedSelections_CountsOnlyNewDrafting()
    {
        // The cap bounds specialist calls, so selections that need no drafting do not use it.
        var selections = Enumerable
            .Range(0, Cap)
            .Select(index => Create(index))
            .Concat(
                Enumerable
                    .Range(Cap, 5)
                    .Select(index => Create(index) with { DraftingInstruction = null })
            );
        var previous = Enumerable
            .Range(Cap, 5)
            .Select(index => new CriterionSuggestion(
                $"criterion-{index}",
                CriterionSuggestionAction.Create,
                $"Criterion {index}",
                "Needed",
                null,
                null,
                null,
                CriterionExamples.Draft
            ))
            .ToArray();

        var batch = CriterionTaskPreparation.Prepare(
            selections.ToArray(),
            previous,
            "Source",
            "",
            Scale,
            new ObservedCriterionReferences([])
        );

        Assert.Equal(Cap, batch.Tasks.Count);
    }

    [Fact]
    public async Task CriterionDraftBatch_TwentyDrafts_RunsEverySpecialist()
    {
        using var client = FixtureChatClient.From(CriterionExamples.Draft);

        var result = await RunBatchAsync(client, Prepare(Cap));

        Assert.Equal(Cap, result.Results.Count);
        Assert.Equal(Cap, client.Requests.Count);
    }

    [Fact]
    public async Task CriterionDraftBatch_TwentyOneDrafts_FailsBeforeAnyProviderCall()
    {
        using var client = FixtureChatClient.From(CriterionExamples.Draft);
        var tasks = Enumerable
            .Range(0, Cap + 1)
            .Select(index => new CriterionDraftTask(
                $"criterion-{index}",
                $"round/criterion-{index}",
                new($"Source {index}", null, "Draft it", Scale)
            ))
            .ToArray();

        await Assert.ThrowsAnyAsync<Exception>(() => RunBatchAsync(client, new(tasks)));

        Assert.Empty(client.Requests);
    }

    [Fact]
    public async Task OpeningTypeAuthoringWorkflow_PlanOfTwentyOneDrafts_FailsAfterOnlyThePlannerCall()
    {
        var plan = new OpeningTypePlan(
            "Backend engineer",
            "Builds services",
            Enumerable.Range(0, Cap + 1).Select(index => Create(index)).ToArray()
        );
        using var client = new FixtureChatClient(
            JsonSerializer.Serialize(plan, OpeningTypeDraftAgent.Json)
        );
        var workflow = OpeningTypeAuthoringWorkflow.Build(client, "fixture-deployment");
        var input = new OpeningTypeDraftInput(
            new("Backend engineer", "Builds services", "", []),
            "Create the Opening type with one criterion per skill.",
            Scale
        );

        await using var run = await InProcessExecution.RunStreamingAsync(
            workflow,
            input,
            cancellationToken: Token
        );
        var failed = false;
        await foreach (var item in run.WatchStreamAsync(blockOnPendingRequest: false, Token))
        {
            if (item is WorkflowErrorEvent)
                failed = true;
            Assert.IsNotType<RequestInfoEvent>(item);
        }

        Assert.True(failed);
        Assert.Single(client.Requests);
    }

    private static CriterionDraftBatch Prepare(int count) =>
        CriterionTaskPreparation.Prepare(
            Enumerable.Range(0, count).Select(index => Create(index)).ToArray(),
            [],
            "Source",
            "",
            Scale,
            new ObservedCriterionReferences([])
        );

    private static CriterionSelection Create(int index) =>
        new(
            $"criterion-{index}",
            CriterionSuggestionAction.Create,
            $"Criterion {index}",
            "Needed",
            null,
            null,
            null,
            $"Draft criterion {index}"
        );

    private static async Task<CriterionDraftBatchResult> RunBatchAsync(
        FixtureChatClient client,
        CriterionDraftBatch batch
    )
    {
        await using var run = await InProcessExecution.RunStreamingAsync(
            CriterionDraftBatchSteps.Build(client, "fixture-deployment"),
            batch,
            cancellationToken: Token
        );
        CriterionDraftBatchResult? result = null;
        await foreach (var item in run.WatchStreamAsync(blockOnPendingRequest: false, Token))
        {
            if (item is WorkflowErrorEvent error)
                throw error.Exception!;
            if (item is WorkflowOutputEvent { Data: CriterionDraftBatchResult output })
                result = output;
        }

        return result ?? throw new InvalidOperationException("No batch result.");
    }
}
