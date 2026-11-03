using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.InferenceTests.Hiring.InterviewContent;

public sealed class InterviewContentRulesTests
{
    private static InterviewContentDraft Draft =>
        new(
            InterviewContentKind.Question,
            new("Retries", "Explain retry behavior.", "", "", "", ""),
            [new("http", 1, [new("strong", "Concrete evidence.", "Probe depth.")])]
        );

    [Fact]
    public void InterviewContentRules_IncompleteDraft_AllowsSaveButRefusesPublication()
    {
        var content = new InterviewContentDraft(
            InterviewContentKind.Question,
            new("", "", "", "", "", ""),
            []
        );
        InterviewContentRules.ValidateDraft(content, "");
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentRules.ValidatePublished(content)
        );
        InterviewContentRules.ValidatePublished(Draft);
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("bad-revision")]
    [InlineData("empty-slug")]
    [InlineData("bad-kind")]
    [InlineData("long-name")]
    [InlineData("long-prompt")]
    public void InterviewContentRules_InvalidDraft_RefusesSave(string scenario)
    {
        var content = scenario switch
        {
            "duplicate" => Draft with { Criteria = [new("http", 1, []), new("http", 2, [])] },
            "bad-revision" => Draft with { Criteria = [new("http", 0, [])] },
            "empty-slug" => Draft with { Criteria = [new("", 1, [])] },
            "bad-kind" => Draft with { Kind = (InterviewContentKind)0 },
            "long-name" => Draft with { Text = Draft.Text with { Name = new string('x', 201) } },
            _ => Draft with { Text = Draft.Text with { Prompt = new string('x', 64001) } },
        };
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentRules.ValidateDraft(content, "")
        );
    }

    [Fact]
    public void InterviewContentDraft_CallerMutatesSourceList_PreservesReadOnlySelection()
    {
        var references = new List<InterviewCriterionReference>
        {
            new("http", 1, [new("strong", "Concrete evidence.", "Probe depth.")]),
        };
        var content = Draft with { Criteria = references };
        references.Clear();
        Assert.Single(content.Criteria);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<InterviewCriterionReference>)content.Criteria).Clear()
        );
    }

    private static IReadOnlyList<InterviewCriterionSource> Sources =>
        [
            new(
                "http",
                1,
                true,
                new(
                    "HTTP",
                    "API design",
                    [
                        new("basic", "Basic", "Explains status codes."),
                        new("strong", "Strong", "Handles concurrent retries and failures."),
                    ]
                ),
                []
            ),
        ];

    [Fact]
    public void InterviewContentProposal_SeveralRubricLevels_PreservesDistinctEvidence()
    {
        var guidance = new List<InterviewLevelGuidance>
        {
            new("basic", "Explains status codes.", "Why 409?"),
            new("strong", "Handles concurrent retries.", "What if a process crashes?"),
        };
        var reference = new InterviewCriterionReference("http", 1, guidance);
        guidance.Clear();
        var proposal = new InterviewContentProposal(Draft.Text, [reference]);
        InterviewContentRules.ValidateProposal(proposal, Sources);
        Assert.Equal(2, reference.LevelGuidance.Count);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<InterviewLevelGuidance>)reference.LevelGuidance).Clear()
        );
    }

    [Theory]
    [InlineData("different-criterion")]
    [InlineData("different-revision")]
    [InlineData("missing-criterion")]
    [InlineData("unknown-level")]
    [InlineData("duplicate-level")]
    public void InterviewContentProposal_ChangesProtectedScope_RefusesProposal(string scenario)
    {
        IReadOnlyList<InterviewCriterionReference> references = scenario switch
        {
            "different-criterion" => [new("other", 1, [])],
            "different-revision" => [new("http", 2, [])],
            "missing-criterion" => [],
            "unknown-level" => [new("http", 1, [new("expert", "", "")])],
            _ => [new("http", 1, [new("basic", "", ""), new("basic", "", "")])],
        };
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentRules.ValidateProposal(new(Draft.Text, references), Sources)
        );
    }

    [Fact]
    public void InterviewContentProposal_NoLevelGuidance_AllowsGeneralQuestion()
    {
        InterviewContentRules.ValidateProposal(new(Draft.Text, [new("http", 1, [])]), Sources);
    }
}
