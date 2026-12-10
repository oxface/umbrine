using Microsoft.EntityFrameworkCore;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed class OpenReportingMonths(TimeReportingDbContext db) : IOpenReportingMonths
{
    public async Task<bool> IsMonthOpenAsync(
        Guid personId,
        DateOnly workDate,
        CancellationToken cancellationToken
    )
    {
        var month = new DateOnly(workDate.Year, workDate.Month, 1);
        return !await db.MonthClosures.AnyAsync(
            closure => closure.PersonId == personId && closure.MonthStart == month,
            cancellationToken
        );
    }
}
