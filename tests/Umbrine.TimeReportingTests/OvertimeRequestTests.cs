using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReportingTests;

public sealed class OvertimeRequestTests
{
    private static readonly DateOnly Monday = new(2026, 9, 14);
    private static readonly Guid Atlas = Guid.NewGuid();
    private static readonly ReportingActor Reporter = new(
        Guid.NewGuid(),
        new(2026, 9, 15, 9, 0, 0, TimeSpan.Zero)
    );
    private static readonly ReportingActor Approver = new(
        Guid.NewGuid(),
        new(2026, 9, 15, 10, 0, 0, TimeSpan.Zero)
    );
    private static readonly ReportingActor Resubmitter = new(
        Reporter.UserId,
        new(2026, 9, 16, 9, 0, 0, TimeSpan.Zero)
    );

    [Fact]
    public void Unit_ResubmittedOnAnotherProject_VoidsAndKeepsTheDecisionAsHistory()
    {
        var request = Approved();
        var original = request.Work;

        request.ReconcileWithResubmittedWork(
            Work(Guid.NewGuid(), Monday, 24) with
            {
                ProjectName = "Boreal",
            },
            Monday,
            Resubmitter
        );

        Assert.Equal(Resubmitter.ActedAt, request.VoidedAt);
        Assert.Equal(Resubmitter.UserId, request.VoidedByUserId);
        Assert.Equal(OvertimeStatus.Approved, request.Status);
        Assert.Equal(Approver.ActedAt, request.DecidedAt);
        Assert.Equal(original, request.Work);
        Assert.Equal(3, request.Version);
        Assert.Throws<InvalidOperationException>(() =>
            request.ReconcileWithResubmittedWork(original, Monday, Resubmitter)
        );
    }

    [Fact]
    public void Unit_VoidedPendingRequest_CannotBeDecided()
    {
        var request = Pending();
        request.ReconcileWithResubmittedWork(Work(Guid.NewGuid(), Monday, 24), Monday, Resubmitter);

        Assert.Throws<OvertimeConflictException>(() =>
            request.Decide(new(OvertimeStatus.Approved, request.Version), Approver)
        );
        Assert.Equal(OvertimeStatus.Pending, request.Status);
    }

    [Theory]
    [InlineData(1, 24)]
    [InlineData(8, 24)]
    [InlineData(0, 22)]
    public void Unit_ResubmittedOnTheSameProject_KeepsTheDecisionAndFollowsTheWork(
        int days,
        int hours
    )
    {
        var request = Approved();
        var workDate = Monday.AddDays(days);
        var weekStart = Monday.AddDays(days / 7 * 7);

        request.ReconcileWithResubmittedWork(
            Work(Atlas, workDate, hours) with
            {
                ArticleName = "Operations",
            },
            weekStart,
            Resubmitter
        );

        Assert.Null(request.VoidedAt);
        Assert.Equal(OvertimeStatus.Approved, request.Status);
        Assert.Equal(workDate, request.Work.WorkDate);
        Assert.Equal(hours, request.Work.EntryHours);
        Assert.Equal("Operations", request.Work.ArticleName);
        Assert.Equal(weekStart, request.WeekStart);
        Assert.Equal(3, request.Hours);
        Assert.Equal(3, request.Version);
    }

    [Fact]
    public void Unit_ResubmittedUnchanged_KeepsTheRequestVersion()
    {
        var request = Pending();

        request.ReconcileWithResubmittedWork(Work(Atlas, Monday, 24), Monday, Resubmitter);

        Assert.Null(request.VoidedAt);
        Assert.Equal(1, request.Version);
        request.Decide(new(OvertimeStatus.Approved, 1), Approver);
        Assert.Equal(OvertimeStatus.Approved, request.Status);
    }

    [Fact]
    public void Unit_AdvanceRequest_DoesNotFollowReportedWork()
    {
        var plan = OvertimeRequest.CreateAdvance(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Riley Employee",
            Monday,
            Atlas,
            "Atlas",
            Monday,
            4,
            null,
            Reporter
        );

        Assert.Throws<InvalidOperationException>(() =>
            plan.ReconcileWithResubmittedWork(Work(Guid.NewGuid(), Monday, 24), Monday, Resubmitter)
        );
        Assert.Null(plan.VoidedAt);
    }

    private static OvertimeRequest Pending() =>
        OvertimeRequest.CreateActual(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Riley Employee",
            Guid.NewGuid(),
            Monday,
            Work(Atlas, Monday, 24),
            3,
            4,
            null,
            Reporter
        );

    private static OvertimeRequest Approved()
    {
        var request = Pending();
        request.Decide(new(OvertimeStatus.Approved, request.Version), Approver);
        return request;
    }

    private static OvertimeWork Work(Guid projectId, DateOnly workDate, decimal hours) =>
        new(projectId, "Atlas", "Support", workDate, hours);
}
