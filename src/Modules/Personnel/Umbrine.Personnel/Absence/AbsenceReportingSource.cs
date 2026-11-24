using System.Text.Json;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Absence;

internal sealed class AbsenceReportingSource(PersonnelDbContext db) : IAbsenceReportingSource
{
    public async Task<IReadOnlyList<ReportableAbsence>> ListSicknessAsync(
        Guid[] personIds,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    ) =>
        await db
            .Absences.AsNoTracking()
            .Where(row =>
                personIds.Contains(row.PersonId)
                && row.Period.StartOn <= endsOn
                && (row.Period.EndOn == null || row.Period.EndOn >= startsOn)
                && row.Kind == AbsenceKind.Sickness
                && row.Status == AbsenceStatus.Reported
            )
            .Select(row => new ReportableAbsence(
                row.Id,
                row.PersonId,
                row.Kind,
                row.Status,
                new(row.Period.StartOn, row.Period.EndOn, row.Period.Hours),
                row.IsPaid,
                row.Version
            ))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, AbsencePeriod>> ListReportingPeriodsAtAsync(
        Guid[] absenceIds,
        DateTimeOffset at,
        CancellationToken cancellationToken
    )
    {
        if (absenceIds.Length == 0)
            return new Dictionary<Guid, AbsencePeriod>();

        var keys = absenceIds.Select(id => id.ToString("D")).ToArray();
        var decisions = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(entry =>
                entry.SubjectType == "absence"
                && keys.Contains(entry.SubjectKey)
                && entry.OccurredAt <= at
            )
            .GroupBy(entry => entry.SubjectKey)
            .Select(history =>
                history
                    .OrderByDescending(entry => entry.OccurredAt)
                    .ThenByDescending(entry =>
                        entry.Details.GetProperty(nameof(AbsenceDetail.Version)).GetInt64()
                    )
                    .Select(entry => entry.Details)
                    .First()
            )
            .ToArrayAsync(cancellationToken);

        return decisions
            .Select(details => details.Deserialize<AbsenceDetail>())
            .OfType<AbsenceDetail>()
            .Where(absence => absence.Status is AbsenceStatus.Confirmed or AbsenceStatus.Reported)
            .ToDictionary(absence => absence.Id, absence => absence.Period);
    }
}
