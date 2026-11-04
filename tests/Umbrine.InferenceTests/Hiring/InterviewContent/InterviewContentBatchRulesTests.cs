using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.InferenceTests.Hiring.InterviewContent;

public sealed class InterviewContentBatchRulesTests
{
    private static IReadOnlyList<InterviewCriterionSource> Sources =>
        [
            new(
                "http",
                1,
                true,
                new("HTTP", "API design", [new("basic", "Basic", "Routes and responses.")]),
                []
            ),
        ];

    private static InterviewContentProposal Item(string prompt = "Explain API error contracts.") =>
        new(new("Question", prompt, "", "", "", ""), [new("http", 1, [])]);

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(11)]
    public void InterviewContentBatchRules_WrongCardinality_RefusesBatch(int count)
    {
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentBatchRules.ValidateProposal(new([Item()]), count, Sources, new([], []))
        );
    }

    [Fact]
    public void InterviewContentBatchRules_ChangesPinnedRevision_RefusesBatch()
    {
        var changed = Item() with { Criteria = [new("http", 2, [])] };
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentBatchRules.ValidateProposal(new([changed]), 1, Sources, new([], []))
        );
    }

    [Fact]
    public void InterviewContentBatchRules_DistinctScopePreservingItems_AdmitsBatch()
    {
        InterviewContentBatchRules.ValidateProposal(
            new([Item(), Item("Explain cursor pagination.")]),
            2,
            Sources,
            new([], [])
        );
    }
}
