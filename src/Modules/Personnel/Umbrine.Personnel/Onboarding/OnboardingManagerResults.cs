using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Checklists;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel.Onboarding;

internal sealed class OnboardingManagerResults(
    PersonnelDbContext db,
    ChecklistAudit audit,
    TimeProvider clock
)
{
    internal async Task ObserveAsync(ChecklistCaseRecord item, CancellationToken cancellationToken)
    {
        if (!item.Activities.Any(activity => activity.Kind == ChecklistActivityKind.DirectManager))
            return;

        var period = await db
            .ReportingLines.Where(line =>
                line.PersonId == item.PersonId
                && line.CancelledAt == null
                && line.StartsOn <= item.AnchorOn
                && (line.EndsOn == null || line.EndsOn >= item.AnchorOn)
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
            .ChecklistCases.Include(item => item.Activities)
            .Where(item =>
                item.PersonId == timeline.PersonId
                && item.Purpose == ChecklistPurpose.Onboarding
                && item.State == ChecklistState.Active
            )
            .ToArrayAsync(cancellationToken);
        foreach (var item in cases)
        {
            var manager = timeline.Periods.SingleOrDefault(line =>
                line.CancelledAt is null && line.Dates.Includes(item.AnchorOn)
            );
            Apply(item, manager?.Id);
        }
    }

    private void Apply(ChecklistCaseRecord item, Guid? periodId)
    {
        foreach (var activity in item.UpdateManagerResult(periodId, clock.GetUtcNow()))
            audit.Stage(
                ChecklistAudit.CaseSubject(ChecklistPurpose.Onboarding),
                item.Id,
                periodId.HasValue ? "onboarding.manager-satisfied" : "onboarding.manager-reopened",
                new ChecklistAudit.Details(activity.Title, SourcePeriodId: periodId)
            );
    }
}
