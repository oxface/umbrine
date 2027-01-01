using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Interviewers;

namespace Umbrine.InferenceTests.Hiring.Interviewers;

public sealed class InterviewerCoverageTests
{
    private static readonly CriterionDraft Rubric = new(
        "Testing",
        "Evidence",
        [new("basic", "Basic", "Basics"), new("expert", "Expert", "Advanced")]
    );
    private static readonly Guid Person = Guid.NewGuid();
    private static readonly Guid OtherPerson = Guid.NewGuid();

    private static OpeningDraft Draft(string? target = "expert", bool excluded = false) =>
        new("", "", "", null, [], [new("testing", target, OpeningPriority.High, "", excluded)]);

    private static OpeningSource Source(int revision = 1, CriterionDraft? rubric = null) =>
        new(null, null, false, [new("testing", revision, false, false, rubric ?? Rubric)]);

    private static InterviewerQualification Qualification(
        string level = "expert",
        int revision = 1
    ) => new("testing", revision, level, InterviewerCoverage.Fingerprint(Rubric));

    private static OpeningInterviewerMember Member(
        Guid person,
        bool active = true,
        InterviewerQualification? qualification = null
    ) =>
        new(
            person,
            "person",
            "Interviewer",
            active,
            new(
                person,
                "person",
                "Interviewer",
                true,
                1,
                true,
                [new(qualification ?? Qualification(), "Testing", "Expert", false)],
                [".NET"],
                ""
            )
        );

    [Fact]
    public void InterviewerCoverage_SufficientQualifications_CoversTargetWithOverlappingPeople()
    {
        var result = Assert.Single(
            InterviewerCoverage.Resolve(Draft(), Source(), [Member(Person), Member(OtherPerson)])
        );
        Assert.Equal(new[] { Person, OtherPerson }, result.InterviewerIds);
        Assert.Equal("Expert", result.TargetLevel);
        Assert.Equal(OpeningPriority.High, result.Priority);
        Assert.Empty(result.ReviewRequiredIds);
    }

    [Fact]
    public void InterviewerCoverage_QualificationBelowTarget_LeavesGap()
    {
        var result = Assert.Single(
            InterviewerCoverage.Resolve(
                Draft(),
                Source(),
                [Member(Person, qualification: Qualification("basic"))]
            )
        );
        Assert.Empty(result.InterviewerIds);
        Assert.Empty(result.ReviewRequiredIds);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    public void InterviewerCoverage_DifferentRevisionOrChangedRubric_RequiresReview(int revision)
    {
        var changed = revision == 1 ? Rubric with { Description = "Changed expectations" } : Rubric;
        var result = Assert.Single(
            InterviewerCoverage.Resolve(Draft(), Source(revision, changed), [Member(Person)])
        );
        Assert.Empty(result.InterviewerIds);
        Assert.Equal(Person, Assert.Single(result.ReviewRequiredIds));
    }

    [Fact]
    public void InterviewerCoverage_InactiveOrUnspecifiedTargets_UsesEligibilityAndDeclaredScope()
    {
        Assert.Empty(
            Assert
                .Single(InterviewerCoverage.Resolve(Draft(), Source(), [Member(Person, false)]))
                .InterviewerIds
        );
        Assert.Equal(
            Person,
            Assert.Single(
                Assert
                    .Single(
                        InterviewerCoverage.Resolve(
                            Draft(null),
                            Source(),
                            [Member(Person, qualification: Qualification("basic"))]
                        )
                    )
                    .InterviewerIds
            )
        );
    }

    [Fact]
    public void InterviewerCoverage_ExcludedRequirements_RemovesCriterion()
    {
        Assert.Empty(
            InterviewerCoverage.Resolve(Draft(excluded: true), Source(), [Member(Person)])
        );
    }

    [Fact]
    public void InterviewerExpertise_CollectionsAndWillingness_ProtectsStateAndVersions()
    {
        var profile = InterviewerExpertise.Register(Guid.NewGuid(), Person, "person");
        var qualifications = new List<InterviewerQualification> { Qualification() };
        var technologies = new List<string> { " .NET " };
        profile.UpdateExpertise(new(1, false, qualifications, technologies, " Notes "));
        qualifications.Clear();
        technologies.Clear();
        Assert.Single(profile.Qualifications);
        Assert.Equal(".NET", Assert.Single(profile.Technologies));
        Assert.Equal("Notes", profile.Notes);
        Assert.False(profile.IsAcceptingInterviews);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<InterviewerQualificationEntry>)profile.Qualifications).Clear()
        );
        Assert.Throws<NotSupportedException>(() => ((IList<string>)profile.Technologies).Clear());
        Assert.Throws<HiringConflictException>(() =>
            profile.UpdateExpertise(new(1, true, [], [], ""))
        );
        Assert.Throws<HiringValidationException>(() =>
            profile.UpdateExpertise(new(2, true, [Qualification(), Qualification()], [], ""))
        );
        Assert.Throws<HiringValidationException>(() =>
            profile.UpdateExpertise(new(2, true, [], ["React", " react "], ""))
        );
    }

    [Fact]
    public void OpeningInterviewerPool_DuplicateAndStaleRequests_PreservePersonnelSelection()
    {
        var selected = new List<Guid> { Person };
        var pool = OpeningInterviewerPool.Create(Guid.NewGuid(), Guid.NewGuid());
        pool.ReplaceMembers(new(0, selected));
        selected.Clear();
        Assert.Equal(Person, Assert.Single(pool.PersonIds));
        Assert.Throws<NotSupportedException>(() => ((IList<Guid>)pool.PersonIds).Clear());
        Assert.Throws<HiringConflictException>(() => pool.ReplaceMembers(new(0, [])));
        Assert.Throws<HiringValidationException>(() =>
            pool.ReplaceMembers(new(1, [Person, Person]))
        );
    }
}
