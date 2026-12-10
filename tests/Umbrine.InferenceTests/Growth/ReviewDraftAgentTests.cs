using Umbrine.Growth.Contracts;
using Umbrine.Growth.PerformanceReviews.Assistance;

namespace Umbrine.InferenceTests.Growth;

public sealed class ReviewDraftAgentTests
{
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid Peer = Guid.NewGuid();
    private static readonly Guid Standing = Guid.NewGuid();
    private static readonly Guid Baseline = Guid.NewGuid();

    private static readonly SkillDraft Rubric = new(
        "Ability",
        "",
        "",
        [
            new("basic", "Basic", "", [new("theory", "Explain the approach", null)]),
            new("advanced", "Advanced", "", [new("practice", "Use the approach", 1)]),
        ]
    );

    private static ReviewSkillFinding Fresh() =>
        new(
            "ability",
            ReviewFindingOutcome.NotAssessed,
            null,
            "Not observed yet.",
            [],
            "",
            ReviewLevelDecision.Retain
        );

    private static ReviewSkillFinding Reaffirmed(string narrative = "Still applies.") =>
        new(
            "ability",
            ReviewFindingOutcome.Demonstrated,
            "advanced",
            narrative,
            ["practice"],
            "",
            ReviewLevelDecision.Retain,
            ReviewFindingBasis.Reaffirmed,
            Standing
        );

    private static ReviewContributionContent Content(ReviewSkillFinding finding) =>
        new([finding], "Overall");

    private static ReviewSource Source(Guid id, string kind) =>
        new(
            id,
            kind,
            "ability",
            1,
            null,
            null,
            "Approved level",
            "",
            "Former reviewer",
            new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero),
            "advanced",
            [],
            id.ToString("D"),
            "ability@1"
        );

    private static ReviewSkillScope Scope() =>
        new("ability", 1, "Ability", "advanced", [], Rubric, []);

    private static PerformanceReviewDetail Review(
        ReviewSkillFinding own,
        ReviewContributionContent? consolidation = null
    ) =>
        new(
            Id: Guid.NewGuid(),
            Version: 3,
            Person: new(Guid.NewGuid(), "employee", "Employee"),
            State: consolidation is null
                ? PerformanceReviewState.Assessing
                : PerformanceReviewState.Consolidating,
            Preparation: new("Review", "", false, null, null, null, null, null, [], [], []),
            Skills: [Scope()],
            Stages: [],
            Participants: [],
            Contributions:
            [
                new(
                    Peer,
                    2,
                    Content(Reaffirmed()),
                    new DateTimeOffset(2026, 2, 1, 9, 0, 0, TimeSpan.Zero),
                    false,
                    [Scope()]
                ),
                new(Me, 4, Content(own), null, false, [Scope()]),
            ],
            Consolidation: consolidation is null ? null : new(1, consolidation, "stamp", false),
            Sources: [Source(Standing, "standing"), Source(Baseline, "provisional-baseline")],
            History: [],
            AssignedPeople: [],
            CanPrepare: false,
            CanContribute: true,
            CanConsolidate: consolidation is not null,
            CanApprove: false,
            CanReturn: false,
            CanCancel: false,
            CanCoordinate: false,
            CanIncludeSources: false,
            ClosedAt: null
        );

    private static ReviewDraftProposal Proposal(ReviewSkillFinding finding) =>
        new(null, Content(finding), []);

    private static ReviewDraftInput Contribution(PerformanceReviewDetail review) =>
        new(ReviewAssistanceKind.Contribution, Me, "", review, [], []);

    private static ReviewDraftInput Consolidation(PerformanceReviewDetail review) =>
        new(ReviewAssistanceKind.Consolidation, null, "", review, [], []);

    [Fact]
    public void Unit_ContributionCopyingPeerReaffirmation_RejectsUnownedAttestation()
    {
        var review = Review(Fresh());

        Assert.Throws<InvalidOperationException>(() =>
            ReviewDraftAgent.Validate(Proposal(Reaffirmed()), Contribution(review))
        );
    }

    [Fact]
    public void Unit_ContributionWithoutEditableDraft_RejectsProposal()
    {
        var review = Review(Fresh());
        var input = new ReviewDraftInput(
            ReviewAssistanceKind.Contribution,
            Peer,
            "",
            review,
            [],
            []
        );

        Assert.Throws<InvalidOperationException>(() =>
            ReviewDraftAgent.Validate(Proposal(Fresh()), input)
        );
    }

    [Fact]
    public void Unit_ContributionPreservingOwnReaffirmation_AcceptsUnchangedTupleOnly()
    {
        var review = Review(Reaffirmed("My earlier reaffirmation."));

        ReviewDraftAgent.Validate(
            Proposal(Reaffirmed("Refined narrative under the same attestation.")),
            Contribution(review)
        );
        Assert.Throws<InvalidOperationException>(() =>
            ReviewDraftAgent.Validate(
                Proposal(Reaffirmed() with { LevelKey = "basic", AssessedPointKeys = [] }),
                Contribution(review)
            )
        );
        Assert.Throws<InvalidOperationException>(() =>
            ReviewDraftAgent.Validate(
                Proposal(Reaffirmed() with { PriorSourceId = Baseline }),
                Contribution(review)
            )
        );
    }

    [Fact]
    public void Unit_ConsolidationCopyingAssessorReaffirmation_RejectsUnownedAttestation()
    {
        var review = Review(Fresh(), Content(Fresh()));

        Assert.Throws<InvalidOperationException>(() =>
            ReviewDraftAgent.Validate(Proposal(Reaffirmed()), Consolidation(review))
        );
    }

    [Fact]
    public void Unit_ConsolidationPreservingOwnReaffirmation_AcceptsUnchangedTuple()
    {
        var review = Review(Fresh(), Content(Reaffirmed("Consolidator reaffirmed.")));

        ReviewDraftAgent.Validate(
            Proposal(Reaffirmed("Synthesized narrative.")),
            Consolidation(review)
        );
    }

    [Fact]
    public void Unit_DraftWithoutReaffirmation_AcceptsNewAssessment()
    {
        ReviewDraftAgent.Validate(Proposal(Fresh()), Contribution(Review(Fresh())));
        ReviewDraftAgent.Validate(
            Proposal(Fresh()),
            Consolidation(Review(Fresh(), Content(Fresh())))
        );
    }
}
