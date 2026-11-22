using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences
{
    public async Task<AbsenceDetail> DecideLeaveAsync(
        Guid id,
        DecideAbsence request,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRowAsync(id, cancellationToken);
        var userId = UserId;
        if (!grants.Contains(AbsencePermissions.Approve))
            throw new AbsenceNotFoundException();

        row.DecideLeave(userId, request.Decision, request.ExpectedVersion);
        var detail = await SaveAsync(row, "absence.leave-decided", cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return detail;
    }

    public async Task<AbsenceDetail> DecideCoverageAsync(
        Guid id,
        DecideAbsence request,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = await GetRowAsync(id, cancellationToken);
        row.DecideCoverage(UserId, request.Decision, request.ExpectedVersion);
        var detail = await SaveAsync(row, "absence.coverage-decided", cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return detail;
    }

    public async Task<AbsenceDetail> ChangeLeaveCovererAsync(
        Guid id,
        ChangeLeaveCoverer request,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var personId = await GetAbsencePersonIdAsync(id, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockPersonAsync(personId, cancellationToken);
        var row = await GetRowAsync(id, cancellationToken);
        var person = await GetPersonAsync(personId, cancellationToken);
        if (!CanWorkFor(person, grants))
            throw new AbsenceNotFoundException();

        var replacement = await members.FindAsync(request.CoveringUserId, cancellationToken);
        row.ChangeCoverer(
            person.LinkedUserId,
            request.CoveringUserId,
            replacement?.IsActive == true,
            request.ExpectedVersion
        );
        var detail = await SaveAsync(row, "absence.coverer-changed", cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return detail;
    }

    public async Task<AbsenceDetail> CancelLeaveAsync(
        Guid id,
        CancelLeave request,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        var personId = await GetAbsencePersonIdAsync(id, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockPersonAsync(personId, cancellationToken);
        var row = await GetRowAsync(id, cancellationToken);
        var person = await GetPersonAsync(personId, cancellationToken);
        if (person.LinkedUserId != UserId || row.Kind != AbsenceKind.Leave)
            throw new AbsenceNotFoundException();

        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var today = DateOnly.FromDateTime(
            TimeZoneInfo
                .ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), calendar.TimeZoneId)
                .DateTime
        );
        row.CancelLeave(today, request.ExpectedVersion);
        var detail = await SaveAsync(row, "absence.leave-cancelled", cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return detail;
    }
}
