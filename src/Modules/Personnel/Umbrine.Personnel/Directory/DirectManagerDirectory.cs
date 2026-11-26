using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Directory;

internal sealed class DirectManagerDirectory(
    PersonnelDbContext db,
    IOrganizationAccess organizations,
    TimeProvider clock
) : IDirectManagerDirectory
{
    public async Task<EffectiveDirectManager> CurrentAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var today = DateOnly.FromDateTime(
            TimeZoneInfo
                .ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), calendar.TimeZoneId)
                .DateTime
        );
        var manager = await (
            from line in db.ReportingLines.AsNoTracking()
            join person in db.People.AsNoTracking() on line.ManagerId equals person.Id
            where
                line.PersonId == personId
                && line.CancelledAt == null
                && line.StartsOn <= today
                && (line.EndsOn == null || line.EndsOn >= today)
                && person.RecordedProfile != null
            select new
            {
                Person = new ReportingPerson(
                    person.Id,
                    person.Slug,
                    person.RecordedProfile!.DisplayName
                ),
                person.LinkedUserId,
            }
        ).SingleOrDefaultAsync(cancellationToken);

        return new(today, manager?.Person, manager?.LinkedUserId);
    }
}
