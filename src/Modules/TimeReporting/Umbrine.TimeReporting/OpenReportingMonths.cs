using Microsoft.EntityFrameworkCore;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed class OpenReportingMonths(TimeReportingDbContext db) : IOpenReportingMonths
{
    public async Task<DateOnly> FindEarliestOpenMonthAsync(
        Guid personId,
        DateOnly notBefore,
        CancellationToken cancellationToken
    )
    {
        var month = new DateOnly(notBefore.Year, notBefore.Month, 1);
        var closed = await db
            .MonthClosures.AsNoTracking()
            .Where(closure => closure.PersonId == personId && closure.MonthStart >= month)
            .OrderBy(closure => closure.MonthStart)
            .Select(closure => closure.MonthStart)
            .ToArrayAsync(cancellationToken);

        foreach (var closedMonth in closed)
        {
            if (closedMonth != month)
                break;

            month = month.AddMonths(1);
        }

        return month;
    }
}
