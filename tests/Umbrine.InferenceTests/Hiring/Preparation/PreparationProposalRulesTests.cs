using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Considerations.Preparation.Authoring;
using Umbrine.Hiring.Considerations.Preparation.Authoring.Tools;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Inference;
using Umbrine.InferenceEvals.Hiring.Preparation;

namespace Umbrine.InferenceTests.Hiring.Preparation;

public sealed class PreparationProposalRulesTests
{
    // Use the same synthetic source contract as the production-graph eval; assertions exercise policy, not transport fixtures.
    private static InterviewPreparationDraftInput Input() =>
        JsonSerializer.Deserialize<InterviewPreparationDraftInput>(
            PreparationEvaluationSuite.Load(false).Scenarios[0].Item.Query,
            JsonSerializerOptions.Web
        )!;

    private static PreparationCatalogueItem Item(
        InterviewPreparationDraftInput input,
        string slug = "retries"
    ) =>
        new(
            new(slug, 1, InterviewContentKind.Question, slug, 9, ".NET", ["backend"]),
            new(
                InterviewContentKind.Question,
                new(
                    slug,
                    "How do you retry safely?",
                    "Retries",
                    "Examples",
                    "Duplicates",
                    "Failure testing"
                ),
                [new("backend", 1, [])]
            ),
            [new("tech", input.ParticipantIds)]
        );

    private static InterviewPreparationProposal Proposal(InterviewPreparationDraftInput input) =>
        new(
            "Discuss recovery; nine minutes leave a shortfall.",
            [
                new("intro", input.ParticipantIds, []),
                new("tech", input.ParticipantIds, [new("retries", 1, input.ParticipantIds[0])]),
            ]
        );

    [Fact]
    public void PreparationProposal_UnreadNewMaterial_RejectsUntilNativeToolRetrievesExactRevision()
    {
        var input = Input();
        var tools = new PreparationCatalogueTools([Item(input)]);
        var response = new AgentResponse(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(Proposal(input), JsonSerializerOptions.Web)
            )
        );
        Assert.Throws<InferenceException>(() =>
            InterviewPreparationDraftAgent.ReadProposal(response, input, tools)
        );
        tools.ReadMaterial("retries", 1);
        Assert.Equal(
            "retries",
            InterviewPreparationDraftAgent
                .ReadProposal(response, input, tools)
                .Sections[1]
                .Materials[0]
                .Slug
        );
    }

    [Fact]
    public void PreparationProposal_ChangedOrderParticipantOrRevision_RejectsInvalidReferences()
    {
        var input = Input();
        var valid = Proposal(input);
        PreparationProposalRules.Validate(valid, input, [Item(input)]);
        Assert.Throws<HiringValidationException>(() =>
            PreparationProposalRules.Validate(
                valid with
                {
                    Sections = valid.Sections.Reverse().ToArray(),
                },
                input,
                [Item(input)]
            )
        );
        Assert.Throws<HiringValidationException>(() =>
            PreparationProposalRules.Validate(
                valid with
                {
                    Sections = [valid.Sections[0], new("tech", [Guid.NewGuid()], [])],
                },
                input,
                [Item(input)]
            )
        );
        Assert.Throws<HiringValidationException>(() =>
            PreparationProposalRules.Validate(
                valid,
                input,
                [Item(input) with { Material = Item(input).Material with { Revision = 2 } }]
            )
        );
    }

    [Fact]
    public void PreparationCatalogue_PagedSearch_ReportsTotalTimingAndOnlyPositiveEligibility()
    {
        var input = Input();
        var tools = new PreparationCatalogueTools(
            Enumerable.Range(0, 13).Select(i => Item(input, $"question-{i:00}")).ToArray()
        );
        var first = tools.SearchMaterials("tech", input.ParticipantIds[0]);
        var second = tools.SearchMaterials("tech", input.ParticipantIds[0], pageIndex: 1);
        Assert.Equal(10, first.Page.Items.Count);
        Assert.Equal(3, second.Page.Items.Count);
        Assert.Equal(117, first.KnownMinutes);
        Assert.Empty(tools.SearchMaterials("intro", input.ParticipantIds[0]).Page.Items);
        Assert.Empty(tools.SearchMaterials("tech", Guid.NewGuid()).Page.Items);
        Assert.Throws<HiringValidationException>(() => tools.ReadMaterial("foreign", 1));
    }
}
