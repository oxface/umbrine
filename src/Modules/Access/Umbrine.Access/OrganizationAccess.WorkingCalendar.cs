using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Access.Organizations;
using Umbrine.Access.Persistence;
using Umbrine.Access.Structure;

namespace Umbrine.Access;

internal sealed partial class OrganizationAccess
{
    public async Task<DateOnly> GetBusinessDateAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        return await OrganizationCalendarQueries.GetBusinessDateAsync(
            db,
            member.OrganizationId,
            clock.GetUtcNow(),
            cancellationToken
        );
    }

    public async Task<WorkingCalendar> GetWorkingCalendarAsync(
        CancellationToken cancellationToken
    ) =>
        (await GetWorkingCalendarConfigurationAsync(cancellationToken)) with
        {
            LocationHolidays = null,
        };

    public async Task<WorkingCalendar> GetWorkingCalendarConfigurationAsync(
        CancellationToken cancellationToken
    )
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
        if (request.Holidays is null)
            throw new AccessValidationException("organization.working-calendar.holidays-invalid");

        var locationHolidays = request.LocationHolidays
            ?? organization.GetLocationHolidays().ToArray();
        WorkingCalendarBudget.Require(calendarLimits.Value, request.Holidays, locationHolidays);
        if (
            request.Holidays.Any(holiday => holiday is null || holiday.LocationId.HasValue)
            || locationHolidays.Any(holiday => holiday?.LocationId is null)
        )
            throw new AccessValidationException("organization.working-calendar.holidays-invalid");

        if (request.LocationHolidays is not null)
            await ValidateHolidayLocationsAsync(
                db,
                organization.Id,
                locationHolidays,
                cancellationToken
            );

        if (
            !organization.ChangeWorkingCalendar(
                request.TimeZoneId,
                request.WorkingDays,
                [.. request.Holidays, .. locationHolidays],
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
            new OrganizationWorkingCalendarChangedV2(
                calendar.Version,
                calendar.TimeZoneId,
                calendar.WorkingDays.ToArray(),
                [.. organization.GetHolidays(), .. organization.GetLocationHolidays()]
            )
        );
        await SaveAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return calendar;
    }

    private static async Task ValidateHolidayLocationsAsync(
        AccessDbContext db,
        Guid organizationId,
        IReadOnlyList<CalendarHoliday> holidays,
        CancellationToken cancellationToken
    )
    {
        var ids = holidays.Select(holiday => holiday.LocationId!.Value).Distinct().ToArray();
        if (ids.Length == 0)
            return;

        var found = await db.Set<OrganizationStructureDefinition>()
            .CountAsync(
                item =>
                    item.OrganizationId == organizationId
                    && item.Kind == StructureDefinitionKind.Location
                    && ids.Contains(item.Id),
                cancellationToken
            );
        if (found != ids.Length)
            throw new AccessValidationException(
                "organization.working-calendar.holiday-location-invalid"
            );
    }

    private static WorkingCalendar ToWorkingCalendar(OrganizationRow organization) =>
        new(
            organization.TimeZoneId,
            organization.GetWorkingDays().ToArray(),
            organization.GetHolidays(),
            organization.Version,
            organization.GetLocationHolidays()
        );
}
