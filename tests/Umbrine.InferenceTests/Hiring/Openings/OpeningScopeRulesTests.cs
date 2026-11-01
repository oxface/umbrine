using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Openings.Authoring;
using Umbrine.Inference;

namespace Umbrine.InferenceTests.Hiring.Openings;

public sealed class OpeningScopeRulesTests
{
    private static CriterionDraft Content =>
        new(
            "AI Engineering",
            "Develop AI-powered solutions.",
            CriterionRatingScales
                .Proficiency.Select(x => new RubricLevelDraft(
                    x.Key,
                    x.Label,
                    "Observable " + x.Label
                ))
                .ToArray()
        );
    private static OpeningAdditionalCriterionProposal Addition =>
        new(
            new(
                "ai",
                CriterionSuggestionAction.Create,
                "AI Engineering",
                "Coverage is absent.",
                null,
                null,
                null,
                Content
            ),
            "good",
            OpeningPriority.High,
            "Develop AI-powered solutions."
        );
    private static OpeningProposal Proposal =>
        new("Engineer", "Build AI solutions.", [], new(null, [Addition]));
    private static OpeningSource Empty => new(null, null, false, []);

    [Fact]
    public void OpeningScope_MissingCriterion_AdmitsCompleteDraftWithoutInventedIdentity()
    {
        OpeningProposalRules.Validate(Proposal, Empty);
        var references = new OpeningScopeReferences([], []);
        Assert.Empty(references.ResolveProposalSource(Proposal.Scope!).Criteria);
    }

    [Theory]
    [InlineData("unknown-target")]
    [InlineData("priority")]
    [InlineData("null-notes")]
    [InlineData("duplicate")]
    [InlineData("incomplete-rubric")]
    [InlineData("invented-identity")]
    [InlineData("null-addition")]
    public void OpeningScope_InvalidAddition_RejectsProposal(string scenario)
    {
        var item = Addition;
        item = scenario switch
        {
            "unknown-target" => item with { TargetLevelKey = "invented" },
            "priority" => item with { Priority = (OpeningPriority)99 },
            "null-notes" => item with { AssessmentNotes = null! },
            "incomplete-rubric" => item with
            {
                Criterion = item.Criterion with { Content = Content with { Levels = [] } },
            },
            "invented-identity" => item with
            {
                Criterion = item.Criterion with { CriterionSlug = "made-up" },
            },
            "null-addition" => null!,
            _ => item,
        };
        var proposal = Proposal with
        {
            Scope = new(null, scenario == "duplicate" ? [item, item] : [item]),
        };
        Assert.Throws<InferenceException>(() => OpeningProposalRules.Validate(proposal, Empty));
    }

    [Fact]
    public void OpeningScope_UnobservedTypeOrCriterion_RejectsReference()
    {
        var references = new OpeningScopeReferences([], []);
        Assert.Throws<InferenceException>(() =>
            references.ResolveProposalSource(new(new("unknown", 1, 1, "Fits"), []))
        );
        var reused = Addition with
        {
            Criterion = Addition.Criterion with
            {
                Action = CriterionSuggestionAction.Reuse,
                CriterionSlug = "unknown",
                Revision = 1,
                ExpectedVersion = 1,
                Content = null,
            },
        };
        Assert.Throws<InferenceException>(() =>
            references.ResolveProposalSource(new(null, [reused]))
        );
    }

    [Fact]
    public void OpeningScope_InheritedCriterionRepeatedAsAddition_RejectsDuplicate()
    {
        var references = new OpeningScopeReferences([], []);
        references.Record(
            new(
                "type",
                2,
                new(
                    1,
                    new("Type", "Scope", "", [new("ai", 1)]),
                    false,
                    [new("ai", 1, false, Content)]
                )
            )
        );
        references.Criteria.Record(new("ai", 3, true, new(1, Content, "", false)));
        var reused = Addition with
        {
            Criterion = Addition.Criterion with
            {
                Action = CriterionSuggestionAction.Reuse,
                CriterionSlug = "ai",
                Revision = 1,
                ExpectedVersion = 3,
                Content = null,
            },
        };
        Assert.Throws<InferenceException>(() =>
            references.ResolveProposalSource(new(new("type", 1, 2, "Fits"), [reused]))
        );
    }

    [Fact]
    public void OpeningScope_SharedRubricRevision_RequiresCriterionEditor()
    {
        var revision = Addition with
        {
            Criterion = Addition.Criterion with
            {
                Action = CriterionSuggestionAction.Revise,
                CriterionSlug = "ai",
                Revision = 1,
                ExpectedVersion = 2,
                ChangeIntent = CriterionChangeIntent.Extend,
            },
        };
        Assert.Throws<InferenceException>(() =>
            OpeningProposalRules.Validate(Proposal with { Scope = new(null, [revision]) }, Empty)
        );
    }
}
