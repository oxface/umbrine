using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Interviews.Reports;
using Umbrine.Hiring.Interviews.Reports.Authoring;
using Umbrine.Inference;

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

    [Theory]
    [InlineData("good", null)]
    [InlineData(null, "good")]
    public void InterviewReportRules_ConflictingSubstantiveJudgments_RefusesLayoutBaseline(
        string? savedLevel,
        string? pendingLevel
    )
    {
        var error = Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.CreateLayoutBaseline(
                Input with
                {
                    CurrentDraft = Content(savedLevel, "Observed recovery.", "general-notes"),
                    PreviousProposal = Content(pendingLevel, "Observed recovery.", "general-notes"),
                }
            )
        );
        Assert.Equal("hiring.report.layout-conflict", error.Code);
    }

    [Fact]
    public void InterviewReportRules_UncitedManualGap_RefusesLayoutBaseline()
    {
        var pending = Content(null, "");
        var gap = pending.Findings[0] with
        {
            RequirementGap = "No production example demonstrated.",
        };
        var error = Assert.Throws<HiringValidationException>(() =>
            InterviewReportRules.CreateLayoutBaseline(
                Input with
                {
                    CurrentDraft = pending with { Findings = [gap] },
                    PreviousProposal = pending,
                }
            )
        );
        Assert.Equal("hiring.report.layout-conflict", error.Code);
    }

    [Theory]
    [InlineData("level")]
    [InlineData("sources")]
    [InlineData("drop-gap")]
    [InlineData("add-gap")]
    public void InterviewReportDraftAgent_FindingLayoutChangesProtectedContent_RejectsProposal(
        string change
    )
    {
        var original = Content("good", "Observed recovery.", "general-notes").Findings[0] with
        {
            RequirementGap = change == "add-gap" ? null : "No production example demonstrated.",
        };
        var edited = change switch
        {
            "level" => original with { LevelKey = "none" },
            "sources" => original with { SourceKeys = ["transcript"] },
            "drop-gap" => original with { RequirementGap = null },
            "add-gap" => original with { RequirementGap = "An invented gap." },
            _ => throw new ArgumentOutOfRangeException(nameof(change)),
        };
        var previous = new InterviewReportContent("A pending summary.", [original]);
        var input = Input with
        {
            Sources =
            [
                .. Input.Sources,
                new("transcript", "My transcript", "Discussed operations."),
            ],
            PreviousProposal = previous,
        };
        var response = Respond(new("A reformatted summary.", [edited]));

        Assert.Equal(
            edited.LevelKey,
            InterviewReportDraftAgent.ReadProposal(response, input).Findings[0].LevelKey
        );
        var error = Assert.Throws<InferenceException>(() =>
            InterviewReportDraftAgent.ReadProposal(
                response,
                input with
                {
                    LayoutScope = InterviewReportRefinementScope.ReportLayout,
                }
            )
        );
        Assert.Equal(InferenceFailure.InvalidOutput, error.Failure);
    }

    [Fact]
    public void InterviewReportDraftAgent_FindingsOnlyLayout_KeepsManualSummaryAndAdoptsFindingProse()
    {
        var previous = Content("good", "Observed recovery.", "general-notes") with
        {
            Summary = "My manual summary.",
        };
        var response = Respond(
            new(
                "Do not replace the author's summary.",
                [previous.Findings[0] with { Evidence = "Observation: recovery demonstrated." }]
            )
        );
        var result = InterviewReportDraftAgent.ReadProposal(
            response,
            Input with
            {
                CurrentDraft = new("My manual summary.", []),
                PreviousProposal = previous,
                LayoutScope = InterviewReportRefinementScope.FindingsLayout,
            }
        );

        Assert.Equal("My manual summary.", result.Summary);
        Assert.Equal(
            "Observation: recovery demonstrated.",
            Assert.Single(result.Findings).Evidence
        );
    }

    [Fact]
    public void InterviewReportDraftAgent_SummaryLayoutWithManualComment_PreservesPendingEvidenceAndGap()
    {
        var unassessed = Content(null, "Observed recovery.", "general-notes").Findings[0] with
        {
            RequirementGap = "No production example demonstrated.",
        };
        var result = InterviewReportDraftAgent.ReadProposal(
            Respond(
                new("Reformatted summary.", [unassessed with { SourceKeys = ["unavailable"] }])
            ),
            Input with
            {
                LayoutScope = InterviewReportRefinementScope.SummaryLayout,
                PreviousProposal = new("Pending summary.", [unassessed]),
                CurrentDraft = new("", [new("backend", null, "", "Manual comment.", [])]),
            }
        );

        var finding = Assert.Single(result.Findings);
        Assert.Null(finding.LevelKey);
        Assert.Equal("Observed recovery.", finding.Evidence);
        Assert.Equal("Manual comment.", finding.Comment);
        Assert.Equal("general-notes", Assert.Single(finding.SourceKeys));
        Assert.Equal("No production example demonstrated.", finding.RequirementGap);
    }

    private static AgentResponse Respond(InterviewReportContent proposal) =>
        new(
            new ChatMessage(
                ChatRole.Assistant,
                JsonSerializer.Serialize(proposal, JsonSerializerOptions.Web)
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
