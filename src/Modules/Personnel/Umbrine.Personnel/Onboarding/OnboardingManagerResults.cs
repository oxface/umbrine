using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Onboarding;

internal sealed class OnboardingManagerResults(
    PersonnelDbContext db,
    OnboardingAudit audit,
    TimeProvider clock
)
{
    internal async Task ObserveAsync(OnboardingCaseRecord item, CancellationToken cancellationToken)
    {
        if (!item.Activities.Any(activity => activity.Kind == OnboardingActivityKind.DirectManager))
            return;

        var period = await db
            .ReportingLines.Where(line =>
                line.PersonId == item.PersonId
                && line.CancelledAt == null
                && line.StartsOn <= item.JoiningOn
                && (line.EndsOn == null || line.EndsOn >= item.JoiningOn)
            )
            .Select(line => (Guid?)line.Id)
            .SingleOrDefaultAsync(cancellationToken);
        Apply(item, period);
    }

    /// <summary>Observes the updated manager aggregate inside its originating write transaction.</summary>
    internal async Task ObserveTimelineAsync(
        PersonReportingTimeline timeline,
        CancellationToken cancellationToken
    )
    {
        var cases = await db
            .OnboardingCases.Include(item => item.Activities)
            .Where(item =>
                item.PersonId == timeline.PersonId && item.State == OnboardingState.Active
            )
            .ToArrayAsync(cancellationToken);
        foreach (var item in cases)
        {
            var manager = timeline.Periods.SingleOrDefault(line =>
                line.CancelledAt is null && line.Dates.Includes(item.JoiningOn)
            );
            Apply(item, manager?.Id);
        }
    }

    private void Apply(OnboardingCaseRecord item, Guid? periodId)
    {
        foreach (var activity in item.UpdateManagerResult(periodId, clock.GetUtcNow()))
            audit.Stage(
                OnboardingAudit.CaseSubject,
                item.Id,
                periodId.HasValue ? "onboarding.manager-satisfied" : "onboarding.manager-reopened",
                new OnboardingAudit.Details(activity.Title, SourcePeriodId: periodId)
            );
    }
}
