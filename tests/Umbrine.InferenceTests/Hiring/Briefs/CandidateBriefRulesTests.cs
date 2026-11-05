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
    private static CandidateBriefContent WithWarnings(params CandidateBriefWarning[] warnings) =>
        new(
            "Prepare",
            [new("backend", "", "Clarify the source issue.", []) { Warnings = warnings }]
        );

    [Fact]
    public void BriefWarnings_NoSources_KeepsMissingEvidenceUnknown()
    {
        CandidateBriefRules.ValidateProposal(
            WithWarnings(
                new CandidateBriefWarning(
                    CandidateBriefWarningKind.MissingEvidence,
                    "No relevant sources were supplied.",
                    []
                )
            ),
            Opening(),
            new("", "")
        );
    }

    [Theory]
    [InlineData(CandidateBriefWarningKind.MissingEvidence)]
    [InlineData(CandidateBriefWarningKind.ReportedMismatch)]
    [InlineData(CandidateBriefWarningKind.ConflictingSources)]
    public void BriefWarnings_UnfinishedManualWarning_AllowsDraftButRejectsGeneratedOutput(
        CandidateBriefWarningKind kind
    )
    {
        var content = WithWarnings(new CandidateBriefWarning(kind, "", []));
        CandidateBriefRules.ValidateReferences(content, Opening(), new("CV", "Notes"));
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.ValidateProposal(content, Opening(), new("CV", "Notes"))
        );
    }

    [Theory]
    [InlineData(CandidateBriefWarningKind.ReportedMismatch, 0, false)]
    [InlineData(CandidateBriefWarningKind.ReportedMismatch, 1, true)]
    [InlineData(CandidateBriefWarningKind.ConflictingSources, 1, false)]
    [InlineData(CandidateBriefWarningKind.ConflictingSources, 2, true)]
    public void BriefWarnings_GeneratedMismatchOrConflict_RequiresSupportingSources(
        CandidateBriefWarningKind kind,
        int sourceCount,
        bool allowed
    )
    {
        string[] sources = sourceCount switch
        {
            0 => [],
            1 => ["cv"],
            _ => ["cv", "screening-notes"],
        };
        var content = WithWarnings(
            new CandidateBriefWarning(kind, "Clarify the explicit source statement.", sources)
        );
        if (allowed)
            CandidateBriefRules.ValidateProposal(content, Opening(), new("CV", "Notes"));
        else
            Assert.Throws<HiringValidationException>(() =>
                CandidateBriefRules.ValidateProposal(content, Opening(), new("CV", "Notes"))
            );
    }

    [Fact]
    public void BriefWarnings_UnavailableOrRepeatedSource_RejectsWarning()
    {
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.ValidateReferences(
                WithWarnings(
                    new CandidateBriefWarning(
                        CandidateBriefWarningKind.ConflictingSources,
                        "Conflicting claims",
                        ["cv", "screening-notes"]
                    )
                ),
                Opening(),
                new("CV", "")
            )
        );
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.Validate(
                WithWarnings(
                    new CandidateBriefWarning(
                        CandidateBriefWarningKind.ReportedMismatch,
                        "Mismatch",
                        ["cv", "cv"]
                    )
                )
            )
        );
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.Validate(
                WithWarnings(
                    new CandidateBriefWarning((CandidateBriefWarningKind)99, "Unknown kind", [])
                )
            )
        );
    }

    [Fact]
    public void BriefWarnings_DuplicateGeneratedIssues_RejectsRedundantWarnings()
    {
        var issue = new CandidateBriefWarning(
            CandidateBriefWarningKind.MissingEvidence,
            "No recovery examples.",
            ["cv"]
        );
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.ValidateProposal(
                WithWarnings(issue, issue),
                Opening(),
                new("CV", "")
            )
        );
    }

    [Fact]
    public void BriefWarningContract_CallerCollections_AreDetachedAndReadOnly()
    {
        var keys = new List<string> { "cv" };
        var warnings = new List<CandidateBriefWarning>
        {
            new CandidateBriefWarning(
                CandidateBriefWarningKind.MissingEvidence,
                "Clarify recovery.",
                keys
            ),
        };
        var content = WithWarnings(warnings.ToArray());
        keys.Clear();
        warnings.Clear();
        Assert.Single(content.Findings[0].Warnings);
        Assert.Single(content.Findings[0].Warnings[0].SourceKeys);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CandidateBriefWarning>)content.Findings[0].Warnings).Clear()
        );
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)content.Findings[0].Warnings[0].SourceKeys).Clear()
        );
    }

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

    [Fact]
    public void BriefSources_SelectedBackground_AllowsDistinctCitationAndRejectsUnselectedContent()
    {
        var content = new CandidateBriefContent(
            "Prepare",
            [
                new(
                    "backend",
                    "Background reports Python APIs.",
                    "Verify scope.",
                    ["candidate-background"]
                ),
            ]
        );
        CandidateBriefRules.ValidateProposal(
            content,
            Opening(),
            new("", "") { BackgroundNotes = "Candidate reports maintaining Python APIs." }
        );
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.ValidateReferences(
                content,
                Opening(),
                new("", "Screening is not background.")
            )
        );
    }

    [Fact]
    public void BriefWarnings_ThreeConflictingSources_PreservesAllAttributions()
    {
        var content = WithWarnings(
            new CandidateBriefWarning(
                CandidateBriefWarningKind.ConflictingSources,
                "Clarify the three incompatible claims.",
                ["cv", "screening-notes", "candidate-background"]
            )
        );
        CandidateBriefRules.ValidateProposal(
            content,
            Opening(),
            new("Five years.", "One year.") { BackgroundNotes = "Three years." }
        );
        Assert.Throws<HiringValidationException>(() =>
            CandidateBriefRules.ValidateProposal(
                content,
                Opening(),
                new("Five years.", "One year.")
            )
        );
    }
}
