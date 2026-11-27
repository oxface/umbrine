using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.ReportingLines;

internal sealed partial class PersonReportingTimeline
{
    internal PersonReportingLineChangedV1 Import(
        string sourceKey,
        ReportingPerson manager,
        DateOnly startsOn,
        DateOnly? endsOn,
        IReadOnlyDictionary<Guid, ReportingPerson> people
    )
    {
        if (manager.Id == PersonId)
            throw new PersonnelValidationException("personnel.reporting-line.self");

        var dates = ReportingLineDates.Record(startsOn, endsOn);
        var existing = periods.SingleOrDefault(item => item.ImportSourceKey == sourceKey);
        if (existing is null)
        {
            var created = new PersonReportingLine(
                OrganizationId,
                PersonId,
                manager.Id,
                dates,
                null,
                sourceKey
            );
            periods.Add(created);
            Version++;
            return new(null, created.Describe(manager), null, null);
        }

        if (existing.CancelledAt is not null || existing.StartsOn != startsOn)
            throw new PersonnelValidationException("import.relationship-identity-changed");

        var before = existing.Describe(people[existing.ManagerId]);
        if (existing.ManagerId != manager.Id || existing.EndsOn != endsOn)
        {
            if (EffectivePeriods().Any(item => item.PreviousPeriodId == existing.Id))
                throw new PersonnelValidationException("import.relationship-handover");

            existing.CorrectImportedPeriod(manager.Id, endsOn);
            Version++;
        }

        return new(before, existing.Describe(manager), null, null);
    }

    internal bool ImportedPeriodOverlaps(PersonReportingLinePeriod period)
    {
        var dates = new ReportingLineDates(period.StartsOn, period.EndsOn);
        return EffectivePeriods()
            .Any(item => item.Id != period.Id && item.Dates.Intersect(dates) is not null);
    }
}
