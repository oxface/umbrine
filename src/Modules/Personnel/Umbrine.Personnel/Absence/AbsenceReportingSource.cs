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
}
