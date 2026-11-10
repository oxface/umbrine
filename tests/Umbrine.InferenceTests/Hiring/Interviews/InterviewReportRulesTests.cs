using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Interviews.Reports;

namespace Umbrine.InferenceTests.Hiring.Interviews;

public sealed class InterviewReportRulesTests
{
    private static readonly InterviewCriterion Criterion = new(
        "backend",
        1,
        new(
            "Backend",
            "Build services",
            [
                new("none", "None", "Cannot describe HTTP"),
                new("good", "Good", "Implements reliable recovery"),
            ]
        ),
        "good",
        ""
    );
    private static InterviewReportDraftInput Input =>
        new(
            "Synthetic",
            "Backend",
            [Criterion],
            [new("general-notes", "My notes", "Observed a recovery example")],
            new("", []),
            "Draft findings"
        );

    private static InterviewReportContent Content(
        string? level,
        string evidence = "Observed a recovery example",
        params string[] keys
    ) => new("Private summary", [new("backend", level, evidence, "", keys)]);

    [Theory]
    [InlineData(null)]
    [InlineData("none")]
    [InlineData("good")]
    public void InterviewReportRules_KnownNullableLevel_PreservesUnassessedAndExplicitRubricValues(
        string? level
    )
    {
        var content = Content(level, "Observed a recovery example", "general-notes");
        InterviewReportRules.ValidateProposal(content, Input);
        Assert.Equal(level, content.Findings[0].LevelKey);
    }

    [Theory]
    [InlineData("unknown", "general-notes", "Observed recovery")]
    [InlineData("good", "other-assessor", "Observed recovery")]
    [InlineData("good", "general-notes", "")]
    public void InterviewReportRules_InvalidProposalReferenceOrEvidence_RejectsOutput(
        string level,
        string source,
        string evidence
    ) =>
        Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.ValidateProposal(Content(level, evidence, source), Input)
        );

    [Fact]
    public void InterviewReportRules_RatedWithoutCitation_RejectsOutput() =>
        Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.ValidateProposal(Content("good"), Input)
        );

    [Fact]
    public void InterviewReportRules_MissingOrDuplicateFinding_RejectsOutput()
    {
        Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.ValidateProposal(new("Summary", []), Input)
        );
        var finding = Content(null).Findings[0];
        Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.ValidateProposal(new("Summary", [finding, finding]), Input)
        );
    }

    [Fact]
    public void InterviewReportRules_IncompleteManualDraft_AllowsAutosaveWithoutSubmissionValidation() =>
        InterviewReportRules.Validate(
            new("", [new("backend", "good", "", "", [])]),
            "",
            new(false, [], ""),
            [Criterion]
        );

    [Fact]
    public void InterviewReportRules_SelectedSources_ExcludesUnselectedBlankAndUnknownNotes()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var blank = Guid.NewGuid();
        var selected = InterviewReportRules.SelectSources(
            new(false, [first, blank, Guid.NewGuid()], "Transcript"),
            new(
                1,
                "Unselected general notes",
                [
                    new(first, null, "backend", null, "Selected"),
                    new(second, null, null, null, "Unselected"),
                    new(blank, null, null, null, "  "),
                ]
            )
        );
        Assert.Equal([$"note:{first:D}", "transcript"], selected.Select(source => source.Key));
    }

    [Fact]
    public void InterviewReportFinding_CollectionAssignment_CopiesInputAndPreventsMutation()
    {
        string[] keys = ["general-notes"];
        var finding = new InterviewReportFinding("backend", null, "", "", keys);
        keys[0] = "changed";
        Assert.Equal("general-notes", finding.SourceKeys[0]);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)finding.SourceKeys)[0] = "changed"
        );
    }

    [Fact]
    public void InterviewReportRules_UnknownOverallRating_RejectsDraft() =>
        Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.Validate(
                Content(null),
                "",
                new(false, [], ""),
                [Criterion],
                (InterviewOverallRating)99
            )
        );

    [Fact]
    public void InterviewReportRules_ExplicitGapWithoutCitation_RejectsProposal() =>
        Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.ValidateProposal(
                new(
                    "Summary",
                    [
                        Content(null).Findings[0] with
                        {
                            RequirementGap = "The stated .NET requirement is not met.",
                        },
                    ]
                ),
                Input
            )
        );

    private static InterviewReportDetail CompletionDraft(
        InterviewReportContent content,
        InterviewOverallRating? rating
    ) =>
        new(
            "interview",
            1,
            content,
            "My impression",
            new(true, [], ""),
            "source",
            false,
            new(
                "interview",
                1,
                "Candidate",
                "Opening",
                "Interview",
                30,
                DateTimeOffset.UtcNow,
                "",
                new(InterviewClockStatus.NotStarted, DateTimeOffset.UtcNow, []),
                null,
                true,
                1,
                [],
                [Criterion],
                []
            ),
            new(1, "Observed a recovery example", []),
            new("", ""),
            rating,
            InterviewReportState.Draft,
            1,
            null
        );

    [Fact]
    public void InterviewReportCompletion_UnassessedAreasWithHumanRecommendation_AllowsCompletion() =>
        InterviewReportRules.ValidateCompletion(
            CompletionDraft(Content(null, ""), InterviewOverallRating.StrongYes)
        );

    [Theory]
    [InlineData(null, "Summary", null, "")]
    [InlineData(InterviewOverallRating.Yes, "", null, "")]
    [InlineData(InterviewOverallRating.Yes, "Summary", "good", "")]
    public void InterviewReportCompletion_MissingRecommendationSummaryOrAssessedReason_RejectsCompletion(
        InterviewOverallRating? rating,
        string summary,
        string? level,
        string evidence
    ) =>
        Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.ValidateCompletion(
                CompletionDraft(Content(level, evidence) with { Summary = summary }, rating)
            )
        );

    [Fact]
    public void InterviewReportCompletion_UnavailableCitations_RejectsCompletion() =>
        Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.ValidateCompletion(
                CompletionDraft(Content(null, "", "removed-source"), InterviewOverallRating.Maybe)
            )
        );
}
