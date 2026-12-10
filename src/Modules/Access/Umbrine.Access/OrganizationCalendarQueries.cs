using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal static class OrganizationCalendarQueries
{
    internal static async Task<DateOnly> GetBusinessDateAsync(
        AccessDbContext db,
        Guid organizationId,
        DateTimeOffset at,
        CancellationToken cancellationToken
    )
    {
        var timeZone = await db
            .Organizations.Where(row => row.Id == organizationId)
            .Select(row => row.TimeZoneId)
            .SingleAsync(cancellationToken);

        return DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(at, timeZone).DateTime
        );
    }
}
