using Umbrine.Hiring.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.InferenceTests.Hiring.Preparation;

public sealed class InterviewPreparationRulesTests
{
    private static readonly Guid First = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Second = Guid.Parse("00000000-0000-0000-0000-000000000002");

    private static OpeningInterviewerPoolDetail Pool() =>
        new(
            1,
            new[] { First, Second }
                .Select(id => new OpeningInterviewerMember(
                    id,
                    id.ToString(),
                    "Interviewer",
                    true,
                    new(id, "person", "Interviewer", true, 1, true, [], [], "")
                ))
                .ToArray(),
            [
                new("backend", 1, "Backend", null, null, [First, Second], []),
                new("testing", 1, "Testing", null, null, [First, Second], []),
            ]
        );

    private static OpeningBlueprintSection Section(
        string key = "tech",
        string[]? criteria = null
    ) =>
        new(
            key,
            "Technical",
            "Explore evidence",
            "Technical interviewer",
            15,
            criteria ?? ["backend", "testing"]
        );

    private static PreparationMaterialSource Material(
        string slug = "one",
        int? minutes = 9,
        Guid[]? exclusions = null
    ) =>
        new(
            new(
                slug,
                1,
                InterviewContentKind.Question,
                "Question",
                minutes,
                ".NET",
                ["backend", "testing"]
            ),
            new Dictionary<string, int> { ["backend"] = 1, ["testing"] = 1 },
            true,
            true,
            (exclusions ?? []).ToHashSet()
        );

    private static PreparedInterviewSection Prepared(
        OpeningBlueprintSection? section = null,
        PreparedMaterial[]? items = null
    ) => new(section ?? Section(), new((section ?? Section()).Key, [First], items ?? []));

    [Fact]
    public void PreparationFeasibility_BackupMaterial_DoesNotInflatePlannedTimeOrCoverage()
    {
        var result = Assert.Single(
            InterviewPreparationRules.Analyze(
                [
                    Prepared(
                        items:
                        [
                            new("one", 1, First)
                            {
                                IsBackup = true,
                                Rationale = "Optional follow-up",
                            },
                        ]
                    ),
                ],
                Pool(),
                [Material()]
            )
        );
        Assert.Equal(9, result.AvailableKnownMinutes);
        Assert.Equal(0, result.SelectedKnownMinutes);
        Assert.Empty(result.CoveredCriterionSlugs);
        Assert.Contains("material-coverage-gap", result.WarningCodes);
        Assert.DoesNotContain("selected-under-budget", result.WarningCodes);
    }

    [Fact]
    public void PreparationFeasibility_MultiCriterionItem_CountsDurationOnce()
    {
        var result = Assert.Single(
            InterviewPreparationRules.Analyze([Prepared()], Pool(), [Material()])
        );
        Assert.Equal(9, result.AvailableKnownMinutes);
        Assert.Contains("available-shortfall", result.WarningCodes);
    }

    [Fact]
    public void PreparationFeasibility_SelectedMultiCriterionItem_ReportsEachCoveredCriterion()
    {
        var result = Assert.Single(
            InterviewPreparationRules.Analyze(
                [Prepared(items: [new("one", 1, First)])],
                Pool(),
                [Material()]
            )
        );
        Assert.Equal(9, result.SelectedKnownMinutes);
        Assert.Equal(["backend", "testing"], result.CoveredCriterionSlugs);
        Assert.DoesNotContain("material-coverage-gap", result.WarningCodes);
        Assert.DoesNotContain("selected-under-budget", result.WarningCodes);
    }

    [Fact]
    public void PreparationUsage_ShorterUseWithoutGuide_RejectsUnexplainedScopeReduction()
    {
        var selection = new PreparedMaterial("one", 1, First) { PlannedMinutes = 3 };
        Assert.Throws<HiringValidationException>(() =>
            InterviewPreparationRules.ValidateUsage(selection, Material().Material)
        );
        InterviewPreparationRules.ValidateUsage(
            selection with
            {
                DiscussionGuide =
                    "Ask only about redelivery; omit implementation design. Deeper recovery remains to verify.",
            },
            Material().Material
        );
    }

    [Fact]
    public void PreparationFeasibility_AdaptedUse_UsesItsBudgetWithoutChangingLibraryInventory()
    {
        var usage = new PreparedMaterial("one", 1, First)
        {
            PlannedMinutes = 3,
            DiscussionGuide = "Brief duplicate-delivery probe.",
        };
        var result = Assert.Single(
            InterviewPreparationRules.Analyze([Prepared(items: [usage])], Pool(), [Material()])
        );
        Assert.Equal(3, result.SelectedKnownMinutes);
        Assert.Equal(9, result.AvailableKnownMinutes);
        Assert.DoesNotContain("selected-under-budget", result.WarningCodes);
    }

    [Fact]
    public void PreparationFeasibility_PartialQualificationOrRevisionMatch_LeavesOtherCriterionUncovered()
    {
        var result = Assert.Single(
            InterviewPreparationRules.Analyze(
                [Prepared(items: [new("one", 1, First)])],
                Pool(),
                [
                    Material() with
                    {
                        CriterionRevisions = new Dictionary<string, int>
                        {
                            ["backend"] = 1,
                            ["testing"] = 2,
                        },
                    },
                ]
            )
        );
        Assert.Equal(["backend"], result.CoveredCriterionSlugs);
        Assert.Contains("material-coverage-gap", result.WarningCodes);
    }

    [Fact]
    public void PreparationFeasibility_MissingDuration_ReportsUncertaintyAndKnownShortfall()
    {
        var result = Assert.Single(
            InterviewPreparationRules.Analyze(
                [Prepared(items: [new("one", 1, First)])],
                Pool(),
                [Material(minutes: null)]
            )
        );
        Assert.Equal(0, result.SelectedKnownMinutes);
        Assert.Equal(1, result.SelectedUnknownDurations);
        Assert.Contains("selected-duration-unknown", result.WarningCodes);
        Assert.Contains("available-duration-unknown", result.WarningCodes);
    }

    [Fact]
    public void PreparationFeasibility_StructuralSection_DoesNotRequireLibraryMaterial()
    {
        var result = Assert.Single(
            InterviewPreparationRules.Analyze([Prepared(Section(criteria: []))], Pool(), [])
        );
        Assert.DoesNotContain("available-shortfall", result.WarningCodes);
        Assert.DoesNotContain("material-coverage-gap", result.WarningCodes);
        Assert.DoesNotContain("selected-under-budget", result.WarningCodes);
    }

    [Fact]
    public void PreparationEligibility_PersonalExclusion_LeavesAnotherParticipantEligible()
    {
        var material = Material(exclusions: [First]);
        Assert.False(InterviewPreparationRules.IsEligible(material, Section(), First, Pool()));
        Assert.True(InterviewPreparationRules.IsEligible(material, Section(), Second, Pool()));
    }

    [Fact]
    public void PreparationEligibility_RevisionMismatch_DoesNotInferCoverageFromTechnology()
    {
        var material = Material() with
        {
            CriterionRevisions = new Dictionary<string, int> { ["backend"] = 2 },
        };
        Assert.False(InterviewPreparationRules.IsEligible(material, Section(), First, Pool()));
    }

    [Fact]
    public void PreparationFeasibility_DuplicateAcrossSections_DoesNotInflateSelectedTime()
    {
        var results = InterviewPreparationRules.Analyze(
            [
                Prepared(items: [new("one", 1, First)]),
                Prepared(Section("second"), [new("one", 1, First)]),
            ],
            Pool(),
            [Material()]
        );
        Assert.Equal(9, results.Sum(x => x.SelectedKnownMinutes));
        Assert.Contains("duplicate-material", results[1].WarningCodes);
        Assert.Empty(results[1].CoveredCriterionSlugs);
    }

    [Fact]
    public void PreparationFeasibility_UnavailableMaterial_RetainsSelectionWithWarning()
    {
        var result = Assert.Single(
            InterviewPreparationRules.Analyze(
                [Prepared(items: [new("one", 1, First)])],
                Pool(),
                [Material() with { IsActive = false }]
            )
        );
        Assert.Contains("material-unavailable", result.WarningCodes);
        Assert.Empty(result.CoveredCriterionSlugs);
        Assert.Contains("material-coverage-gap", result.WarningCodes);
    }

    [Fact]
    public void PreparationValidation_UnassignedOrDuplicateMaterial_RejectsInvalidSelection()
    {
        Assert.Throws<HiringValidationException>(() =>
            InterviewPreparationRules.Validate([new("tech", [First], [new("one", 1, Second)])])
        );
        Assert.Throws<HiringValidationException>(() =>
            InterviewPreparationRules.Validate([
                new("tech", [First], [new("one", 1, First), new("one", 2, First)]),
            ])
        );
        Assert.Throws<HiringValidationException>(() =>
            InterviewPreparationRules.Validate([new("tech", [First, First], [])])
        );
    }

    [Fact]
    public void PreparationAggregate_SavedSelection_CopiesCollectionsAndChecksVersion()
    {
        Guid[] people = [First];
        PreparedMaterial[] materials = [new("one", 1, First)];
        var blueprint = new OpeningBlueprintContent("Interview", "", 15, [Section()]);
        var row = InterviewPreparation.Create(Guid.NewGuid(), Guid.NewGuid());
        var request = new SaveInterviewPreparation([new("tech", people, materials)], 0, "source");
        row.Save(request, blueprint);
        people[0] = Second;
        materials[0] = new("changed", 2, Second);
        Assert.Equal(First, row.Sections[0].ParticipantIds[0]);
        Assert.Equal("one", row.Sections[0].Materials[0].Slug);
        Assert.Throws<HiringConflictException>(() => row.Save(request, blueprint));
    }
}
