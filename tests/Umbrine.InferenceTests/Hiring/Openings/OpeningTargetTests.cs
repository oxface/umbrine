using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings;

namespace Umbrine.InferenceTests.Hiring.Openings;

public sealed class OpeningTargetTests
{
    private static OpeningSource Rubric(params string[] keys) =>
        new(
            "Backend",
            1,
            true,
            [
                new(
                    "testing",
                    1,
                    true,
                    true,
                    new("Testing", "", keys.Select(x => new RubricLevelDraft(x, x, "")).ToArray())
                ),
            ]
        );

    private static OpeningDraft Draft(Opening opening, string slug, string? target) =>
        opening.ToDraft() with
        {
            Requirements = [new(slug, target, null, "", false)],
        };

    [Theory]
    [InlineData("testing", "missing")]
    [InlineData("detached", "good")]
    public void OpeningSave_NewTargetOutsideEffectiveRubric_RejectsWithoutChange(
        string slug,
        string target
    )
    {
        var opening = Opening.Create(Guid.NewGuid(), DateTimeOffset.UtcNow);

        var error = Assert.Throws<HiringValidationException>(() =>
            opening.Save(Draft(opening, slug, target), Rubric("good", "strong"))
        );

        Assert.Equal("hiring.opening.target-invalid", error.Code);
        Assert.Equal(1, opening.Version);
        Assert.Empty(opening.Requirements);
    }

    [Fact]
    public void OpeningSave_RetainedTargetAfterRubricChange_KeepsItButRejectsAChangedOne()
    {
        var opening = Opening.Create(Guid.NewGuid(), DateTimeOffset.UtcNow);
        opening.Save(Draft(opening, "testing", "expert"), Rubric("good", "expert"));

        opening.Save(Draft(opening, "testing", "expert"), Rubric("good", "principal"));
        Assert.Equal("expert", Assert.Single(opening.Requirements).TargetLevelKey);

        Assert.Throws<HiringValidationException>(() =>
            opening.Save(Draft(opening, "testing", "strong"), Rubric("good", "principal"))
        );
        opening.Save(Draft(opening, "testing", "principal"), Rubric("good", "principal"));
        opening.Save(Draft(opening, "testing", null), Rubric("good", "principal"));
        Assert.Null(Assert.Single(opening.Requirements).TargetLevelKey);
    }
}
