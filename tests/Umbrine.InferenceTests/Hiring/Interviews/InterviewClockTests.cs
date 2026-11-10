using Umbrine.Hiring.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Interviews;

namespace Umbrine.InferenceTests.Hiring.Interviews;

public sealed class InterviewClockTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 10, 10, 0, 0, TimeSpan.Zero);

    private static InterviewSession Session()
    {
        var organization = Guid.NewGuid();
        var preparation = InterviewPreparation.Create(organization, Guid.NewGuid());
        preparation.Save(
            new([new("intro", [], []), new("tech", [], [])], 0, "source"),
            new(
                "Interview",
                "",
                30,
                [new("intro", "Intro", "", "", 5, []), new("tech", "Technical", "", "", 25, [])]
            )
        );
        return InterviewSession.Create(
            organization,
            Guid.NewGuid(),
            new(Guid.NewGuid(), "Candidate", "Opening", preparation, "source", [], []),
            "",
            Now
        );
    }

    [Fact]
    public void InterviewClock_SwitchPauseAndResume_RetainsNonoverlappingIntervals()
    {
        var session = Session();
        session.ChangeClock(new(session.Version, InterviewClockAction.Start, "intro", null), Now);
        session.ChangeClock(
            new(session.Version, InterviewClockAction.Start, "tech", null),
            Now.AddMinutes(2)
        );
        session.ChangeClock(
            new(session.Version, InterviewClockAction.Pause, null, null),
            Now.AddMinutes(5)
        );
        session.ChangeClock(
            new(session.Version, InterviewClockAction.Start, "tech", null),
            Now.AddMinutes(10)
        );
        session.ChangeClock(
            new(session.Version, InterviewClockAction.Finish, null, null),
            Now.AddMinutes(14)
        );
        Assert.Equal(InterviewClockStatus.Finished, session.ClockStatus);
        Assert.Equal(3, session.TimeSlices.Count);
        Assert.Equal(
            9,
            session.TimeSlices.Sum(slice => (slice.EndedAt!.Value - slice.StartedAt).TotalMinutes)
        );
        Assert.All(session.TimeSlices, slice => Assert.NotNull(slice.EndedAt));
    }

    [Theory]
    [InlineData(InterviewClockAction.Start, "missing", null)]
    [InlineData(InterviewClockAction.Start, "tech", "unprepared-question")]
    [InlineData(InterviewClockAction.Pause, null, null)]
    [InlineData(InterviewClockAction.Finish, "intro", null)]
    [InlineData((InterviewClockAction)99, null, null)]
    public void InterviewClock_InvalidTransition_RejectsWithoutMutation(
        InterviewClockAction action,
        string? section,
        string? material
    )
    {
        var session = Session();
        Assert.Throws<HiringValidationException>(() =>
            session.ChangeClock(new(session.Version, action, section, material), Now)
        );
        Assert.Equal(1, session.Version);
        Assert.Empty(session.TimeSlices);
        Assert.Equal(InterviewClockStatus.NotStarted, session.ClockStatus);
    }

    [Fact]
    public void InterviewClock_FinishAndContinue_PreservesEarlierIntervalsAndExcludesTheGap()
    {
        var session = Session();
        session.ChangeClock(new(session.Version, InterviewClockAction.Finish, null, null), Now);
        Assert.Empty(session.TimeSlices);
        session.ChangeClock(
            new(session.Version, InterviewClockAction.Start, "intro", null),
            Now.AddMinutes(10)
        );
        session.ChangeClock(
            new(session.Version, InterviewClockAction.Finish, null, null),
            Now.AddMinutes(12)
        );
        var completed = Assert.Single(session.TimeSlices);
        session.ChangeClock(
            new(session.Version, InterviewClockAction.Start, "tech", null),
            Now.AddMinutes(20)
        );
        Assert.Equal(InterviewClockStatus.Running, session.ClockStatus);
        Assert.Equal(2, session.TimeSlices.Count);
        Assert.Equal(Now.AddMinutes(12), completed.EndedAt);
        Assert.Equal(Now.AddMinutes(20), session.TimeSlices[1].StartedAt);
        Assert.Throws<HiringConflictException>(() =>
            session.ChangeClock(new(1, InterviewClockAction.Finish, null, null), Now)
        );
    }
}
