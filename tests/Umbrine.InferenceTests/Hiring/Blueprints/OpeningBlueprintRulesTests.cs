using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Openings.Blueprints;

namespace Umbrine.InferenceTests.Hiring.Blueprints;

public sealed class OpeningBlueprintRulesTests
{
    private static OpeningDetail Opening(bool excluded = false) =>
        new(
            "engineer",
            1,
            new("Engineer", "", "", null, [], [new("backend", null, null, "", excluded)]),
            "source",
            new(
                null,
                null,
                false,
                [new("backend", 1, false, true, new("Backend", "Build services", []))]
            )
        );

    private static OpeningBlueprintSection Section(
        string key,
        int? minutes,
        string role = "Technical"
    ) => new(key, key, "Discuss scope", role, minutes, ["backend"]);

    [Fact]
    public void BlueprintBudget_UnknownSection_KeepsFollowingOffsetsUnknown()
    {
        var content = new OpeningBlueprintContent(
            "Plan",
            "",
            60,
            [Section("intro", 5, "PM"), Section("technical", null), Section("end", 5, "PM")]
        );
        var analysis = OpeningBlueprintRules.Analyze(content, Opening());
        Assert.Equal(10, analysis.AllocatedMinutes);
        Assert.Equal(1, analysis.UnknownSections);
        Assert.Null(analysis.Timeline[1].EndsAtMinute);
        Assert.Null(analysis.Timeline[2].StartsAtMinute);
        Assert.True(analysis.Timeline[1].IsHandoff);
        Assert.DoesNotContain(analysis.Warnings, x => x.Code == "budget-unallocated");
    }

    [Fact]
    public void BlueprintBudget_Overallocated_DraftRemainsValidWithWarning()
    {
        var content = new OpeningBlueprintContent(
            "Plan",
            "",
            30,
            [Section("first", 20), Section("second", 20)]
        );
        OpeningBlueprintRules.Validate(content, "");
        var analysis = OpeningBlueprintRules.Analyze(content, Opening());
        Assert.Equal(-10, analysis.RemainingMinutes);
        Assert.Contains(analysis.Warnings, x => x.Code == "budget-exceeded");
        Assert.False(analysis.Timeline[1].IsHandoff);
        Assert.Equal(20, analysis.Timeline[1].StartsAtMinute);
    }

    [Fact]
    public void BlueprintBudget_MultiCriterionSection_CountsMinutesOnce()
    {
        var section = Section("discussion", 20) with { CriterionSlugs = ["backend", "cloud"] };
        var analysis = OpeningBlueprintRules.Analyze(new("Plan", "", 30, [section]), Opening());
        Assert.Equal(20, analysis.AllocatedMinutes);
        Assert.Contains(
            analysis.Warnings,
            x => x.Code == "criterion-unavailable" && x.CriterionSlug == "cloud"
        );
        Assert.Contains(analysis.Warnings, x => x.Code == "budget-unallocated");
    }

    [Fact]
    public void BlueprintReferences_NewForeignCriterion_RejectsButRetainedReferenceIsAdvisory()
    {
        var content = new OpeningBlueprintContent(
            "Plan",
            "",
            null,
            [Section("discussion", null) with { CriterionSlugs = ["foreign"] }]
        );
        Assert.Throws<HiringValidationException>(() =>
            OpeningBlueprintRules.ValidateReferences(content, Opening())
        );
        OpeningBlueprintRules.ValidateReferences(content, Opening(), content);
    }

    [Fact]
    public void BlueprintReferences_ExcludedCriteria_DoNotRequireCoverage()
    {
        Assert.DoesNotContain(
            OpeningBlueprintRules.Analyze(new("", "", null, []), Opening(true)).Warnings,
            x => x.Code == "criterion-uncovered"
        );
        Assert.Contains(
            OpeningBlueprintRules.Analyze(new("", "", null, []), Opening()).Warnings,
            x => x.Code == "criterion-uncovered"
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1441)]
    public void BlueprintBudget_InvalidMinutes_RejectsDraft(int minutes) =>
        Assert.Throws<HiringValidationException>(() =>
            OpeningBlueprintRules.Validate(new("", "", minutes, []), "")
        );

    [Fact]
    public void BlueprintSections_RepeatedIdentity_RejectsDraft() =>
        Assert.Throws<HiringValidationException>(() =>
            OpeningBlueprintRules.Validate(
                new("", "", 60, [Section("same", 10), Section("same", 20)]),
                ""
            )
        );

    [Fact]
    public void BlueprintCollections_MutableInput_DoesNotEscapeReadOnlyValues()
    {
        var keys = new List<string> { "backend" };
        var section = Section("discussion", 20) with { CriterionSlugs = keys };
        var sections = new List<OpeningBlueprintSection> { section };
        var content = new OpeningBlueprintContent("Plan", "", 30, sections);
        keys.Clear();
        sections.Clear();
        Assert.Single(content.Sections);
        Assert.Equal("backend", Assert.Single(content.Sections[0].CriterionSlugs));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<OpeningBlueprintSection>)content.Sections).Clear()
        );
    }
}
