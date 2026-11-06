using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Screening;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.InferenceTests.Hiring;

public sealed class ScreeningDecisionTests
{
    private static Consideration Create() =>
        Consideration.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow
        );

    private static RecordScreeningDecision Request(
        Consideration row,
        ScreeningOutcome outcome,
        string reason = ""
    ) => new(outcome, reason, row.Version, new('a', 64));

    [Fact]
    public void ScreeningDecision_FirstProceedWithoutReason_RecordsAttributionAndVersion()
    {
        var row = Create();
        var actor = Guid.NewGuid();
        var at = DateTimeOffset.UtcNow;
        row.RecordScreeningDecision(
            Request(row, ScreeningOutcome.ProceedToInterview),
            actor,
            at,
            false
        );
        Assert.Equal(2, row.Version);
        Assert.Equal(actor, row.ScreeningDecision!.DecidedBy);
        Assert.Equal(at, row.ScreeningDecision.DecidedAt);
        Assert.Equal(1, row.ScreeningDecision.ConsiderationVersion);
    }

    [Theory]
    [InlineData(ScreeningOutcome.Reject, "")]
    [InlineData(ScreeningOutcome.Reject, " ")]
    [InlineData((ScreeningOutcome)0, "Reason")]
    [InlineData((ScreeningOutcome)42, "Reason")]
    public void ScreeningDecision_InvalidInput_DoesNotChangeAggregate(
        ScreeningOutcome outcome,
        string reason
    )
    {
        var row = Create();
        Assert.Throws<HiringValidationException>(() =>
            row.RecordScreeningDecision(
                Request(row, outcome, reason),
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                false
            )
        );
        Assert.Null(row.ScreeningDecision);
        Assert.Equal(1, row.Version);
    }

    [Fact]
    public void ScreeningDecision_Reconsideration_RequiresReasonAndRetainsPreviousValueOnFailure()
    {
        var row = Create();
        row.RecordScreeningDecision(
            Request(row, ScreeningOutcome.Reject, "  Missing required experience  "),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            true
        );
        var previous = row.ScreeningDecision;
        Assert.Equal("Missing required experience", previous!.Reason);
        Assert.True(previous.WasBriefStale);
        Assert.Throws<HiringValidationException>(() =>
            row.RecordScreeningDecision(
                Request(row, ScreeningOutcome.ProceedToInterview),
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                false
            )
        );
        Assert.Same(previous, row.ScreeningDecision);
        row.RecordScreeningDecision(
            Request(row, ScreeningOutcome.ProceedToInterview, "New evidence reviewed"),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            false
        );
        Assert.Equal(ScreeningOutcome.ProceedToInterview, row.ScreeningDecision!.Outcome);
    }

    [Fact]
    public void ScreeningDecision_ArchivedOrOutdatedCase_RejectsWrite()
    {
        var row = Create();
        var request = Request(row, ScreeningOutcome.ProceedToInterview);
        row.SetArchived(new(true, row.Version));
        Assert.Throws<HiringConflictException>(() =>
            row.RecordScreeningDecision(request, Guid.NewGuid(), DateTimeOffset.UtcNow, false)
        );
        Assert.Throws<HiringConflictException>(() =>
            row.RecordScreeningDecision(
                request with
                {
                    ExpectedVersion = row.Version,
                },
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                false
            )
        );
        Assert.Null(row.ScreeningDecision);
    }
}
