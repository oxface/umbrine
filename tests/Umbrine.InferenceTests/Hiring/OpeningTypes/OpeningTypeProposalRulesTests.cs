using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.Inference;
using Umbrine.InferenceTests.Hiring.Criteria;

namespace Umbrine.InferenceTests.Hiring.OpeningTypes;

public sealed class OpeningTypeProposalRulesTests
{
    private static readonly IReadOnlyList<RatingScaleLevel> Scale =
        CriterionRatingScales.Proficiency;
    private static CriterionSuggestion Create =>
        new(
            "http",
            CriterionSuggestionAction.Create,
            "HTTP APIs",
            "Missing assessment scope.",
            null,
            null,
            null,
            CriterionExamples.Draft
        );
    private static CriterionSuggestion Reuse =>
        new(
            "http",
            CriterionSuggestionAction.Reuse,
            "HTTP APIs",
            "Matches the requested scope.",
            "http",
            1,
            3,
            null
        );

    private static OpeningTypeProposal Proposal(CriterionSuggestion item) =>
        new("Backend", "Backend assessment scope.", [item]);

    [Fact]
    public void OpeningTypeProposalRules_AllActions_AcceptsWellFormedDecisions()
    {
        OpeningTypeProposalRules.Validate(
            new(
                "Backend",
                "Assessment scope.",
                [
                    Create,
                    Reuse with
                    {
                        Key = "testing",
                        CriterionSlug = "testing",
                    },
                    Reuse with
                    {
                        Key = "ops",
                        CriterionSlug = "ops",
                        Action = CriterionSuggestionAction.Revise,
                        Content = CriterionExamples.Draft,
                    },
                ]
            ),
            Scale
        );
    }

    [Fact]
    public void OpeningTypeProposalRules_BoundaryLengths_AcceptsIndependentFieldAndScopeLimits()
    {
        OpeningTypeProposalRules.Validate(
            Proposal(
                Create with
                {
                    Key = new('k', 100),
                    CriterionName = new('n', 200),
                    Reason = new('r', 2000),
                    Content = CriterionExamples.Draft with
                    {
                        Name = new('n', 200),
                        Description = new('d', 8000),
                        Levels = CriterionExamples
                            .Draft.Levels.Select(x => x with { Description = new('d', 8000) })
                            .ToArray(),
                    },
                }
            ) with
            {
                Name = new('n', 200),
                Description = new('d', 8000),
            },
            Scale
        );
        OpeningTypeProposalRules.Validate(
            new(
                "Scope",
                "Maximum number of selected criteria.",
                Enumerable
                    .Range(1, 100)
                    .Select(i => Reuse with { Key = "item-" + i, CriterionSlug = "criterion-" + i })
                    .ToArray()
            ),
            Scale
        );
        OpeningTypeProposalRules.Validate(
            Proposal(Reuse with { CriterionSlug = new('s', 100) }),
            Scale
        );
    }

    public static TheoryData<string, OpeningTypeProposal> InvalidProposals()
    {
        var valid = Proposal(Create);
        return new()
        {
            { "null proposal", null! },
            { "blank name", valid with { Name = " " } },
            { "long name", valid with { Name = new('n', 201) } },
            { "blank description", valid with { Description = " " } },
            { "long description", valid with { Description = new('d', 8001) } },
            { "missing scope", valid with { Criteria = null! } },
            { "empty scope", valid with { Criteria = [] } },
            {
                "too many criteria",
                valid with
                {
                    Criteria = Enumerable
                        .Range(1, 101)
                        .Select(i => Create with { Key = "key-" + i })
                        .ToArray(),
                }
            },
            {
                "oversized total proposal",
                valid with
                {
                    Criteria = Enumerable
                        .Range(1, 100)
                        .Select(i =>
                            Reuse with
                            {
                                Key = "key-" + i,
                                CriterionSlug = "criterion-" + i,
                                Reason = new('r', 2000),
                            }
                        )
                        .ToArray(),
                }
            },
            { "null criterion", valid with { Criteria = [null!] } },
            { "blank key", Proposal(Create with { Key = " " }) },
            { "long key", Proposal(Create with { Key = new('k', 101) }) },
            { "duplicate keys", valid with { Criteria = [Create, Create] } },
            { "unknown action", Proposal(Create with { Action = (CriterionSuggestionAction)99 }) },
            { "blank criterion name", Proposal(Create with { CriterionName = " " }) },
            { "long criterion name", Proposal(Create with { CriterionName = new('n', 201) }) },
            { "blank reason", Proposal(Create with { Reason = " " }) },
            { "long reason", Proposal(Create with { Reason = new('r', 2001) }) },
            { "create with slug", Proposal(Create with { CriterionSlug = "http" }) },
            { "create with revision", Proposal(Create with { Revision = 1 }) },
            { "create with version", Proposal(Create with { ExpectedVersion = 1 }) },
            { "create without content", Proposal(Create with { Content = null }) },
            {
                "create changes the scale",
                Proposal(
                    Create with
                    {
                        Content = CriterionExamples.Draft with
                        {
                            Levels = CriterionExamples.Draft.Levels.Reverse().ToArray(),
                        },
                    }
                )
            },
            { "reuse without slug", Proposal(Reuse with { CriterionSlug = null }) },
            { "reuse with long slug", Proposal(Reuse with { CriterionSlug = new('s', 101) }) },
            { "reuse without revision", Proposal(Reuse with { Revision = null }) },
            { "reuse with nonpositive revision", Proposal(Reuse with { Revision = 0 }) },
            { "reuse without version", Proposal(Reuse with { ExpectedVersion = null }) },
            { "reuse with nonpositive version", Proposal(Reuse with { ExpectedVersion = 0 }) },
            {
                "same criterion twice",
                valid with
                {
                    Criteria = [Reuse, Reuse with { Key = "another-key", Revision = 2 }],
                }
            },
            { "reuse changes content", Proposal(Reuse with { Content = CriterionExamples.Draft }) },
            {
                "create has change intent",
                Proposal(Create with { ChangeIntent = CriterionChangeIntent.Extend })
            },
            {
                "reuse cannot apply extension",
                Proposal(Reuse with { ChangeIntent = CriterionChangeIntent.Extend })
            },
            {
                "unknown change intent",
                Proposal(Reuse with { ChangeIntent = (CriterionChangeIntent)999 })
            },
            {
                "revise without content",
                Proposal(Reuse with { Action = CriterionSuggestionAction.Revise })
            },
            {
                "incomplete revised rubric",
                Proposal(
                    Reuse with
                    {
                        Action = CriterionSuggestionAction.Revise,
                        Content = CriterionExamples.Draft with { Description = "" },
                    }
                )
            },
        };
    }

    [Theory]
    [MemberData(nameof(InvalidProposals))]
    public void OpeningTypeProposalRules_InvalidDecision_RejectsWithInvalidOutput(
        string scenario,
        OpeningTypeProposal proposal
    )
    {
        _ = scenario;
        var error = Assert.Throws<InferenceException>(() =>
            OpeningTypeProposalRules.Validate(proposal, Scale)
        );
        Assert.Equal(InferenceFailure.InvalidOutput, error.Failure);
    }
}
