using Umbrine.Growth.Contracts;
using Umbrine.Growth.ObjectiveAssistance;
using static Umbrine.InferenceTests.Growth.ObjectiveAssistanceExamples;

namespace Umbrine.InferenceTests.Growth;

public sealed class ObjectiveAssistanceTests
{
    [Fact]
    public void ObjectiveAssistance_SourceFingerprint_ExcludesPrivateInstructionAndIncludesSelectedEvidence()
    {
        var input = Input;
        Assert.Equal(
            input.SourceKey(),
            (input with { Instruction = "Different private request" }).SourceKey()
        );
        Assert.NotEqual(
            input.SourceKey(),
            (input with { Source = input.Source with { Description = "Changed" } }).SourceKey()
        );
        Assert.Equal(
            input.SourceKey(),
            (input with { ReviewVersion = 2, AssignmentVersion = 2 }).SourceKey()
        );
        var assigned = input with { Kind = ObjectiveAssistanceKind.SubmittedClaim };
        Assert.NotEqual(
            assigned.SourceKey(),
            (assigned with { AssignmentVersion = 2 }).SourceKey()
        );
    }

    [Fact]
    public void ObjectiveAssistance_CoverageAdmission_RequiresExactRequirementsAndSuppliedCitations()
    {
        var input = Input;
        ObjectiveAssistanceAgent.Validate(Proposal, input);
        Assert.Throws<InvalidOperationException>(() =>
            ObjectiveAssistanceAgent.Validate(Proposal with { Coverage = [] }, input)
        );
        Assert.Throws<InvalidOperationException>(() =>
            ObjectiveAssistanceAgent.Validate(
                Proposal with
                {
                    Coverage = [Proposal.Coverage[0] with { EvidenceKeys = ["invented:0"] }],
                },
                input
            )
        );
        Assert.Throws<InvalidOperationException>(() =>
            ObjectiveAssistanceAgent.Validate(
                Proposal with
                {
                    Coverage =
                    [
                        Proposal.Coverage[0] with
                        {
                            Outcome = CoverageOutcome.Supported,
                            EvidenceKeys = [],
                        },
                    ],
                },
                input
            )
        );
        Assert.Throws<InvalidOperationException>(() =>
            ObjectiveAssistanceAgent.Validate(
                Proposal with
                {
                    Coverage = [Proposal.Coverage[0] with { RequirementKey = "invented" }],
                },
                input
            )
        );
        Assert.Throws<InvalidOperationException>(() =>
            ObjectiveAssistanceAgent.Validate(
                Proposal with
                {
                    Objective = new("Invented objective", "", "", null, []),
                },
                input
            )
        );
    }

    [Fact]
    public void ObjectiveAssistance_CoverageAdmission_RefusesCitationsOfEmptyProgressNotes()
    {
        var emptyNote = Input with
        {
            Source = Input.Source with { Progress = [new("note", new(2026, 11, 1), "  ", [])] },
        };
        var citing = Proposal with
        {
            Coverage =
            [
                Proposal.Coverage[0] with
                {
                    Outcome = CoverageOutcome.Supported,
                    EvidenceKeys = ["note:notes"],
                },
            ],
        };

        Assert.Throws<InvalidOperationException>(() =>
            ObjectiveAssistanceAgent.Validate(citing, emptyNote)
        );
        ObjectiveAssistanceAgent.Validate(citing, Input);
    }

    [Fact]
    public void ObjectiveAssistance_LevelExpansion_IncludesLowerPointsOnlyWithoutExceptions()
    {
        ObjectiveAssistanceSkill skill = new(
            "skill",
            new(
                1,
                new(
                    "Skill",
                    "Description",
                    "",
                    [
                        new("basic", "Basic", "", [new("theory", "T", null)]),
                        new("advanced", "Advanced", "", [new("practical", "P", null)]),
                    ]
                ),
                true
            )
        );
        ObjectiveAgreementScope scope = new(
            "Title",
            "Activities",
            "Evidence",
            null,
            [new("skill", 1, "advanced", null)]
        );
        Assert.Equal(2, ObjectiveAssistanceSources.Expand(scope, [skill]).Length);
        var excepted = skill with
        {
            Revision = skill.Revision with
            {
                Content = skill.Revision.Content with
                {
                    Levels =
                    [
                        skill.Revision.Content.Levels[0],
                        skill.Revision.Content.Levels[1] with
                        {
                            LowerLevelExceptions = "Assess lower points separately",
                        },
                    ],
                },
            },
        };
        Assert.Single(ObjectiveAssistanceSources.Expand(scope, [excepted]));
    }
}
