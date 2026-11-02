using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceTests.Hiring.Openings;

public sealed class OpeningProposalRulesTests
{
    private static readonly OpeningSource Source = new(
        "Backend",
        1,
        false,
        [
            new(
                "testing",
                1,
                true,
                false,
                new(
                    "Testing",
                    "Tests",
                    [new("none", "None", "No experience"), new("strong", "Strong", "Complex tests")]
                )
            ),
        ]
    );
    private static OpeningProposal Proposal =>
        new("Engineer", "Project-specific need.", [new("testing", null, null, "Evidence", false)]);

    [Fact]
    public void OpeningProposal_ExplicitNoneAndUnspecified_PreserveDifferentMeanings()
    {
        OpeningProposalRules.Validate(Proposal, Source);
        OpeningProposalRules.Validate(
            Proposal with
            {
                Requirements =
                [
                    Proposal.Requirements[0] with
                    {
                        TargetLevelKey = "none",
                        IsExcluded = true,
                    },
                ],
            },
            Source
        );
        Assert.NotEqual(
            Proposal,
            Proposal with
            {
                Requirements = [Proposal.Requirements[0] with { TargetLevelKey = "none" }],
            }
        );
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("missing")]
    [InlineData("null")]
    [InlineData("duplicate")]
    [InlineData("bad-priority")]
    [InlineData("unknown-target")]
    [InlineData("empty-name")]
    [InlineData("revision-override")]
    public void OpeningProposal_InvalidRequirement_RejectsOutput(string scenario)
    {
        var item = Proposal.Requirements[0];
        var proposal = scenario switch
        {
            "unknown" => Proposal with
            {
                Requirements = [item with { CriterionSlug = "invented" }],
            },
            "missing" => Proposal with { Requirements = [] },
            "null" => Proposal with { Requirements = null! },
            "duplicate" => Proposal with { Requirements = [item, item] },
            "bad-priority" => Proposal with
            {
                Requirements = [item with { Priority = (OpeningPriority)99 }],
            },
            "unknown-target" => Proposal with
            {
                Requirements = [item with { TargetLevelKey = "expert" }],
            },
            "revision-override" => Proposal with
            {
                Requirements = [item with { RevisionOverride = 2 }],
            },
            _ => Proposal with { Name = "" },
        };
        Assert.Throws<InferenceException>(() => OpeningProposalRules.Validate(proposal, Source));
    }

    [Fact]
    public void OpeningProposal_ExcludingAdditionalCriterion_RequiresExplicitRemovalInstead()
    {
        var source = Source with { Criteria = [Source.Criteria[0] with { IsInherited = false }] };
        Assert.Throws<InferenceException>(() =>
            OpeningProposalRules.Validate(
                Proposal with
                {
                    Requirements = [Proposal.Requirements[0] with { IsExcluded = true }],
                },
                source
            )
        );
    }

    [Fact]
    public void OpeningProposal_NoScopeChange_RequirementsStillDescribeOnlyInheritedCriteria()
    {
        var source = Source with
        {
            Criteria =
            [
                Source.Criteria[0],
                Source.Criteria[0] with
                {
                    CriterionSlug = "additional",
                    IsInherited = false,
                },
            ],
        };
        OpeningProposalRules.Validate(Proposal, source);
        Assert.Throws<InferenceException>(() =>
            OpeningProposalRules.Validate(
                Proposal with
                {
                    Requirements =
                    [
                        Proposal.Requirements[0],
                        Proposal.Requirements[0] with
                        {
                            CriterionSlug = "additional",
                        },
                    ],
                },
                source
            )
        );
    }

    [Fact]
    public void OpeningDraft_IncompleteAndDetachedRequirements_RemainEditable()
    {
        Opening.Validate(
            new(
                "",
                "",
                "",
                null,
                [],
                [new("detached", "retired-key", null, "Keep human notes", true)]
            )
        );
    }

    [Fact]
    public void OpeningSource_RubricChange_ChangesFingerprintWithoutOpeningMutation()
    {
        var changed = Source with
        {
            Criteria =
            [
                Source.Criteria[0] with
                {
                    Content = Source.Criteria[0].Content with { Description = "Changed" },
                },
            ],
        };
        Assert.NotEqual(OpeningSources.Version(Source), OpeningSources.Version(changed));
    }
}
