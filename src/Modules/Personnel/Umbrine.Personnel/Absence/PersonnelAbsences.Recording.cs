using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences
{
    public async Task<AbsenceDetail> RequestLeaveAsync(
        string personSlug,
        RequestLeave request,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        var personId = await GetPersonIdAsync(personSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockPersonAsync(personId, cancellationToken);
        var person = await GetPersonAsync(personId, cancellationToken);
        if (person.LinkedUserId != UserId)
            throw new AbsenceNotFoundException();

        var row = AbsenceRecord.RequestLeave(
            db.RequiredOrganization,
            Guid.CreateVersion7(clock.GetUtcNow()),
            personId,
            UserId,
            await PeopleQueries.SubjectAccountIdsAsync(db, personId, cancellationToken),
            ToWindow(request.Period),
            request.IsPaid,
            request.ApproverUserIds,
            request.CoveringUserId,
            request.Description
        );
        foreach (var approver in row.Approvers)
        {
            if (
                !await readiness.IsReadyAsync(
                    approver,
                    AbsencePermissions.Approve,
                    cancellationToken
                )
            )
                throw new PersonnelValidationException("personnel.absence.approvers-invalid");
        }

        if (
            await members.FindAsync(request.CoveringUserId, cancellationToken)
            is not { IsActive: true }
        )
            throw new PersonnelValidationException("personnel.absence.coverer-invalid");

        db.Absences.Add(row);
        var detail = await SaveAsync(row, "absence.leave-requested", cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return detail;
    }

    public async Task<AbsenceDetail> ReportSicknessAsync(
        string personSlug,
        ReportSickness request,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var personId = await GetPersonIdAsync(personSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockPersonAsync(personId, cancellationToken);
        var person = await GetPersonAsync(personId, cancellationToken);
        if (!CanWorkFor(person, grants))
            throw new AbsenceNotFoundException();

        var row = AbsenceRecord.ReportSickness(
            db.RequiredOrganization,
            Guid.CreateVersion7(clock.GetUtcNow()),
            personId,
            ToWindow(request.Period),
            request.IsPaid
        );
        db.Absences.Add(row);
        var detail = await SaveAsync(row, "absence.sickness-reported", cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return detail;
    }

    public async Task<AbsenceDetail> CorrectSicknessAsync(
        Guid id,
        CorrectSickness request,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var personId = await GetAbsencePersonIdAsync(id, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockPersonAsync(personId, cancellationToken);
        var row = await GetRowAsync(id, cancellationToken);
        var person = await GetPersonAsync(personId, cancellationToken);
        if (!CanWorkFor(person, grants) || row.Kind != AbsenceKind.Sickness)
            throw new AbsenceNotFoundException();

        row.EnsureVersionMatches(request.ExpectedVersion);
        if (!row.CorrectSickness(ToWindow(request.Period), request.IsPaid))
            return ToDetail(row);

        var detail = await SaveAsync(row, "absence.sickness-corrected", cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return detail;
    }

    private static AbsenceWindow ToWindow(AbsencePeriod? period) =>
        period is not null
            ? AbsenceWindow.Create(period.StartOn, period.EndOn, period.Hours)
            : throw new PersonnelValidationException("personnel.absence.period-invalid");
}
