using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings.Preparation;

namespace Umbrine.InferenceTests.Hiring.Openings;

public sealed class OpeningPreparationTests
{
    private static OpeningDetail Basis =>
        new(
            "opening",
            1,
            new("Engineer", "Need", "Context", null, [], []),
            "source",
            new(
                null,
                null,
                false,
                [
                    new(
                        "testing",
                        1,
                        false,
                        false,
                        new("Testing", "Evidence", [new("basic", "Basic", "Tests")])
                    ),
                ]
            )
        );

    [Fact]
    public void OpeningPreparation_ReviewAndAssignmentChanges_PreserveAttributionAndCompareCurrentBasis()
    {
        var person = Guid.NewGuid();
        var row = OpeningPreparation.Create(Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(OpeningPreparationStatus.NotReviewed, row.Status("a"));
        var at = new DateTimeOffset(2026, 11, 3, 10, 0, 0, TimeSpan.Zero);
        row.AssignTeam(new(0, person, person), at.AddHours(-1));
        Assert.Equal(at.AddHours(-1), row.CoordinatorAssignedAt);
        Assert.Equal(at.AddHours(-1), row.ReviewerAssignedAt);

        row.RecordReview(person, Guid.NewGuid(), "Reviewer", "a", " Reviewed ", at);
        Assert.Equal(OpeningPreparationStatus.Reviewed, row.Status("a"));
        Assert.Equal(OpeningPreparationStatus.ChangedSinceReview, row.Status("b"));
        Assert.Equal(OpeningPreparationStatus.Reviewed, row.Status("a"));
        row.AssignTeam(new(row.Version, null, Guid.NewGuid()), at.AddHours(1));
        Assert.Null(row.CoordinatorAssignedAt);
        Assert.Equal(at.AddHours(1), row.ReviewerAssignedAt);
        Assert.Equal(OpeningPreparationStatus.ChangedSinceReview, row.Status("a"));
        Assert.Equal(person, row.ReviewedByPersonId);
        Assert.Equal(at, row.ReviewedAt);
        Assert.Equal("Reviewed", row.ReviewComment);
        Assert.Throws<HiringConflictException>(() => row.AssignTeam(new(0, null, null), at));
    }

    [Theory]
    [InlineData("description")]
    [InlineData("context")]
    [InlineData("rubric")]
    [InlineData("revision")]
    [InlineData("target")]
    [InlineData("priority")]
    [InlineData("excluded")]
    [InlineData("notes")]
    public void OpeningPreparationBasis_AssessmentInputChanges_ChangesFingerprint(string scenario)
    {
        var basis = Basis;
        var source = basis.Source.Criteria[0];
        var changed = scenario switch
        {
            "description" => basis with { Draft = basis.Draft with { Description = "Other need" } },
            "context" => basis with
            {
                Draft = basis.Draft with { BackgroundNotes = "Other constraints" },
            },
            "rubric" => basis with
            {
                Source = basis.Source with
                {
                    Criteria =
                    [
                        source with
                        {
                            Content = source.Content with { Description = "Other evidence" },
                        },
                    ],
                },
            },
            "revision" => basis with
            {
                Source = basis.Source with { Criteria = [source with { Revision = 2 }] },
            },
            _ => basis with
            {
                Draft = basis.Draft with
                {
                    Requirements =
                    [
                        new(
                            "testing",
                            scenario == "target" ? "basic" : null,
                            scenario == "priority" ? OpeningPriority.High : null,
                            scenario == "notes" ? "Follow up" : "",
                            scenario == "excluded"
                        ),
                    ],
                },
            },
        };
        Assert.NotEqual(
            OpeningPreparationBasis.Fingerprint(basis, null),
            OpeningPreparationBasis.Fingerprint(changed, null)
        );
    }

    [Fact]
    public void OpeningPreparationBasis_NamePublicationAndExplicitDefaults_PreserveFingerprint()
    {
        var basis = Basis;
        var changed = basis with
        {
            Version = 9,
            Draft = basis.Draft with
            {
                Name = "New heading",
                Requirements = [new("testing", null, null, "", false)],
            },
            Source = basis.Source with
            {
                Criteria = [basis.Source.Criteria[0] with { IsPublished = true }],
            },
        };
        Assert.Equal(
            OpeningPreparationBasis.Fingerprint(basis, null),
            OpeningPreparationBasis.Fingerprint(changed, null)
        );
    }
}
