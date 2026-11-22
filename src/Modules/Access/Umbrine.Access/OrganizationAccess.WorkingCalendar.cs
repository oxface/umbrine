using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed partial class OrganizationAccess
{
    public async Task<WorkingCalendar> GetWorkingCalendarAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        var organization = await db
            .Organizations.AsNoTracking()
            .SingleAsync(row => row.Id == member.OrganizationId, cancellationToken);

        return ToWorkingCalendar(organization);
    }

    public async Task<WorkingCalendar> SaveWorkingCalendarAsync(
        SaveWorkingCalendar request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var administrator = await authorization.RequireAdministratorAsync(db, cancellationToken);
        var organization = await db.Organizations.SingleAsync(
            row => row.Id == administrator.OrganizationId,
            cancellationToken
        );
        if (
            !organization.ChangeWorkingCalendar(
                request.TimeZoneId,
                request.WorkingDays,
                request.Holidays,
                request.ExpectedVersion
            )
        )
            return ToWorkingCalendar(organization);

        var calendar = ToWorkingCalendar(organization);
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            organization.Id,
            organization.Id,
            new OrganizationWorkingCalendarChangedV1(
                calendar.Version,
                calendar.TimeZoneId,
                calendar.WorkingDays.ToArray(),
                calendar.Holidays.ToArray()
            )
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return calendar;
    }

    private static WorkingCalendar ToWorkingCalendar(OrganizationRow organization) =>
        new(
            organization.TimeZoneId,
            organization.GetWorkingDays().ToArray(),
            organization.GetHolidays().ToArray(),
            organization.Version
        );
}
