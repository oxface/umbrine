using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Considerations.Briefs;
using Umbrine.Hiring.Considerations.Briefs.Authoring;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Inference;

namespace Umbrine.InferenceTests.Hiring.Briefs;

public sealed class CandidateBriefRulesTests
{
    private static OpeningDetail Opening(bool excluded = false) =>
        new(
            "backend",
            1,
            new("Engineer", "", "", null, [], [new("backend", null, null, "", excluded)]),
            "source",
            new(null, null, true, [new("backend", 1, false, true, new("Backend", "", []))])
        );

    [Theory]
    [InlineData("unrelated", "cv", "evidence")]
    [InlineData("backend", "not-a-source", "evidence")]
    [InlineData("backend", "screening-notes", "evidence")]
    public void BriefReferences_UnavailableCriterionOrSource_RejectsDraft(
        string criterion,
        string source,
        string evidence
    )
    {
        var content = new CandidateBriefContent(
            "Summary",
            [new(criterion, evidence, "Verify", source.Length == 0 ? [] : [source])]
        );
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.ValidateReferences(content, Opening(), new("CV", ""))
        );
    }

    [Fact]
    public void BriefDraft_PendingCitation_AllowsEditingButRejectsGeneratedEvidence()
    {
        var content = new CandidateBriefContent(
            "Summary",
            [new("backend", "Reported APIs", "Verify", [])]
        );
        CandidateBriefRules.ValidateReferences(content, Opening(), new("CV", ""));
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.ValidateProposal(content, Opening(), new("CV", ""))
        );
    }

    [Fact]
    public void BriefReferences_MissingEvidence_RemainsUnknownWithoutCitation()
    {
        CandidateBriefRules.ValidateReferences(
            new("Prepare", [new("backend", "", "No source evidence; ask for examples.", [])]),
            Opening(),
            new("", "")
        );
    }

    [Fact]
    public void BriefReferences_ExcludedCriterion_RejectsDraft()
    {
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.ValidateReferences(
                new("Summary", [new("backend", "", "Verify", [])]),
                Opening(true),
                new("", "")
            )
        );
    }

    [Fact]
    public void BriefShape_DuplicateCriterionOrCitation_RejectsDraft()
    {
        var finding = new CandidateBriefFinding("backend", "Reported APIs", "Verify", ["cv"]);
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.Validate(new("Summary", [finding, finding]))
        );
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.Validate(
                new("Summary", [finding with { SourceKeys = ["cv", "cv"] }])
            )
        );
    }

    [Fact]
    public void BriefContract_CallerCollections_CannotMutateSavedViews()
    {
        var sources = new List<string> { "cv" };
        var findings = new List<CandidateBriefFinding>
        {
            new("backend", "Reported APIs", "Verify", sources),
        };
        var brief = new CandidateBriefContent("Summary", findings);
        sources.Clear();
        findings.Clear();
        Assert.Single(brief.Findings);
        Assert.Single(brief.Findings[0].SourceKeys);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CandidateBriefFinding>)brief.Findings).Clear()
        );
    }

    [Fact]
    public void BriefAgent_IncompleteCriterionCoverage_RejectsOutput()
    {
        var input = new CandidateBriefDraftInput(
            "Developer",
            new("CV", ""),
            Opening(),
            new("", []),
            "Draft"
        );
        Assert.Throws<InferenceException>(() =>
            CandidateBriefDraftAgent.ReadProposal(
                new AgentResponse(
                    new ChatMessage(ChatRole.Assistant, "{\"summary\":\"Summary\",\"findings\":[]}")
                ),
                input
            )
        );
    }
}
