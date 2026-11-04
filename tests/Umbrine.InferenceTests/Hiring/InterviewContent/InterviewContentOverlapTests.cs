using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.InferenceTests.Hiring.InterviewContent;

public sealed class InterviewContentOverlapTests
{
    private static InterviewContentProposal Proposal(string prompt) =>
        new(new("Question", prompt, "", "", "", ""), []);

    [Fact]
    public void InterviewContentOverlap_CaseAndWhitespaceVariations_RejectsDuplicate()
    {
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentOverlapRules.Validate(
                [Proposal("Explain retries."), Proposal("  explain\nRETRIES.  ")],
                null
            )
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InterviewContentOverlap_ExistingOrExcludedPrompt_RejectsDuplicate(bool excluded)
    {
        var proposal = Proposal("Explain retries.");
        var context = excluded
            ? new InterviewContentAvoidanceContext(
                [],
                [new(Guid.NewGuid(), proposal, "Another angle please.", DateTimeOffset.UtcNow)]
            )
            : new([new("existing", proposal)], []);
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentOverlapRules.Validate([proposal], context)
        );
    }

    [Fact]
    public void InterviewContentOverlap_DifferentCodeOperators_PreservesDistinctPrompts()
    {
        InterviewContentOverlapRules.Validate(
            [Proposal("What does x + y do?"), Proposal("What does x - y do?")],
            null
        );
    }
}
