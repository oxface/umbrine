using Umbrine.Growth.Assistance;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.PerformanceReviews.Assistance;

namespace Umbrine.InferenceTests.Growth;

public sealed class ReviewCoverageTests
{
    [Fact]
    public void CoverageRequirements_CumulativeAndSelectedPoint_UsesOnlyApplicableRequirements()
    {
        SkillDraft skill = new(
            "Ability",
            "",
            "",
            [
                new("basic", "Basic", "", [new("theory", "Explain the approach", null)]),
                new("advanced", "Advanced", "", [new("practice", "Use the approach", 1)]),
            ]
        );
        Assert.Equal(2, CoverageRules.Expand("ability", 1, skill, "advanced").Length);
        Assert.Equal(
            "practice",
            Assert
                .Single(CoverageRules.Expand("ability", 1, skill, "advanced", "practice"))
                .Reference!.PointKey
        );
        var exception = skill with
        {
            Levels =
            [
                skill.Levels[0],
                skill.Levels[1] with
                {
                    LowerLevelExceptions = "Review prior expectations explicitly",
                },
            ],
        };
        Assert.Single(CoverageRules.Expand("ability", 1, exception, "advanced"));
    }

    private static ReviewCoverageContext Context() =>
        new(
            ReviewAssistanceKind.SelfCoverage,
            [
                new(
                    "ability@1/basic/practice",
                    "Demonstrate practical work",
                    new("ability", 1, "basic", "practice")
                ),
            ],
            [
                new(
                    "self:ability",
                    "ability",
                    "Self-assessment",
                    "I read the guide. I have not performed the exercise."
                ),
            ],
            []
        );

    private static ReviewCoverageProposal Proposal() =>
        new(
            "Practical evidence is missing.",
            [
                new(
                    "ability@1/basic/practice",
                    CoverageOutcome.Gap,
                    "Reading is not practical evidence.",
                    ["self:ability"],
                    ["Can you supply an observed exercise?"]
                ),
            ],
            [new("self:ability", "I have not performed the exercise.")]
        );

    [Theory]
    [InlineData(false, "")]
    [InlineData(true, "Assess basic expectations separately")]
    public void Unit_CoverageWithRepeatedPointKeys_UsesSelectedLevelXp(
        bool includesLowerLevels,
        string lowerLevelExceptions
    )
    {
        SkillDraft rubric = new(
            "Ability",
            "",
            "",
            [
                new("basic", "Basic", "", [new("practice", "Basic exercise", 9)]),
                new(
                    "advanced",
                    "Advanced",
                    "",
                    [new("practice", "Advanced exercise", 1)],
                    includesLowerLevels,
                    lowerLevelExceptions
                ),
            ]
        );
        var review = new PerformanceReviewDetail(
            Id: Guid.NewGuid(),
            Version: 1,
            Person: new(Guid.NewGuid(), "employee", "Employee"),
            State: PerformanceReviewState.Assessing,
            Preparation: new("Review", "", false, null, null, null, null, null, [], [], []),
            Skills: [new("ability", 1, "Ability", "advanced", [], rubric, [])],
            Stages: [],
            Participants: [],
            Contributions: [],
            Consolidation: null,
            Sources: [],
            History: [],
            AssignedPeople: [],
            CanPrepare: false,
            CanContribute: false,
            CanConsolidate: false,
            CanApprove: false,
            CanReturn: false,
            CanCancel: false,
            CanCoordinate: false,
            CanIncludeSources: false,
            ClosedAt: null
        );

        var coverage = ReviewCoverageSources.Capture(
            ReviewAssistanceKind.SelfCoverage,
            null,
            review
        );

        var requirement = Assert.Single(coverage.Requirements);
        Assert.Equal("ability@1/advanced/practice", requirement.Key);
        Assert.Equal("advanced", requirement.Reference!.LevelKey);
        Assert.Equal(1, Assert.Single(coverage.Experience).RequiredXp);
    }

    [Fact]
    public void ReviewCoverage_FabricatedQuotation_RejectsUnobservedText()
    {
        ReviewCoverageSources.Validate(Proposal(), Context());
        Assert.Throws<InvalidOperationException>(() =>
            ReviewCoverageSources.Validate(
                Proposal() with
                {
                    Citations = [new("self:ability", "I completed the exercise.")],
                },
                Context()
            )
        );
    }

    [Fact]
    public void ReviewCoverage_MissingOrForeignRequirement_RejectsIncompleteReport()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ReviewCoverageSources.Validate(Proposal() with { Items = [] }, Context())
        );
        var item = Proposal().Items[0];
        Assert.Throws<InvalidOperationException>(() =>
            ReviewCoverageSources.Validate(
                Proposal() with
                {
                    Items = [item with { RequirementKey = "invented" }],
                },
                Context()
            )
        );
    }

    [Fact]
    public void ReviewCoverage_CitationForDifferentSkill_RejectsMisattributedSupport()
    {
        var context = Context() with
        {
            Material = [new("other", "different-skill", "Other skill", "Other work.")],
        };
        var report = Proposal() with
        {
            Items = [Proposal().Items[0] with { EvidenceKeys = ["other"] }],
            Citations = [new("other", "Other work.")],
        };
        Assert.Throws<InvalidOperationException>(() =>
            ReviewCoverageSources.Validate(report, context)
        );
    }

    [Fact]
    public void CoverageRules_PartialSupportWithoutCitation_RejectsUnsupportedLabel()
    {
        var report = Proposal() with
        {
            Items =
            [
                Proposal().Items[0] with
                {
                    Outcome = CoverageOutcome.Partial,
                    EvidenceKeys = [],
                },
            ],
            Citations = [],
        };
        Assert.Throws<InvalidOperationException>(() =>
            ReviewCoverageSources.Validate(report, Context())
        );
    }

    [Fact]
    public void ReviewCoverage_AgentMessage_ContainsOnlyAdmittedCoverageContext()
    {
        var input = new ReviewDraftInput(
            ReviewAssistanceKind.SelfCoverage,
            Guid.NewGuid(),
            "Check coverage",
            null!,
            [],
            [],
            Context()
        );
        var message = System.Text.Json.JsonDocument.Parse(ReviewDraftAgent.Message(input).Text!);
        Assert.Equal(
            System.Text.Json.JsonValueKind.Null,
            message.RootElement.GetProperty("review").ValueKind
        );
        Assert.Equal(
            "I read the guide. I have not performed the exercise.",
            message
                .RootElement.GetProperty("coverage")
                .GetProperty("material")[0]
                .GetProperty("text")
                .GetString()
        );
    }
}
