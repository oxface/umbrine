using System.Data;
using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    async Task<PersonEmploymentWorkspace> IPersonEmployment.RecordExistingAsync(
        string personSlug,
        RecordExistingEmployment request,
        CancellationToken cancellationToken
    )
    {
        if (!await MayRecordExistingEmploymentAsync(cancellationToken))
            throw new AccessDeniedException();
        if (request.RecordId == Guid.Empty || !Enum.IsDefined(request.Source))
            throw new PersonnelValidationException("personnel.employment.existing-source-required");
        if (request.StartOn == default)
            throw new PersonnelValidationException("personnel.employment.existing-start-required");

        var person = await GetRequiredPersonAsync(personSlug, cancellationToken);
        if (person.RecordedProfile is null)
            throw new PersonnelValidationException("personnel.employment.person-not-applied");

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );
            if (!await IsExistingEmploymentRetryAsync(person.Id, request, cancellationToken))
            {
                if (request.StartOn > await GetEmploymentBusinessDateAsync(cancellationToken))
                    throw new PersonnelValidationException(
                        "personnel.employment.existing-start-in-future"
                    );

                await EnsureEmploymentCanStartAsync(person.Id, request.StartOn, cancellationToken);
                StageExistingEmployment(person, request);
                await SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (Exception error) when (IsEmploymentWriteConflict(error))
        {
            db.ChangeTracker.Clear();
            if (!await IsExistingEmploymentRetryAsync(person.Id, request, cancellationToken))
                throw new PersonnelConflictException();
        }

        return await GetEmploymentWorkspaceAsync(person, cancellationToken);
    }

    private void StageExistingEmployment(PersonRow person, RecordExistingEmployment record)
    {
        db.Add(EmploymentPeriodRow.FromVerifiedRecord(db.RequiredOrganization, person.Id, record));
        StageHistoryEntry(
            person,
            "employment.existing-recorded",
            new ExistingEmploymentRecordedV1(record.RecordId, record.StartOn, record.Source)
        );
    }

    private async Task<DateOnly> GetEmploymentBusinessDateAsync(CancellationToken cancellationToken)
    {
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var now = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
            clock.GetUtcNow(),
            calendar.TimeZoneId
        );
        return DateOnly.FromDateTime(now.DateTime);
    }

    private async Task<bool> MayRecordExistingEmploymentAsync(
        CancellationToken cancellationToken
    ) =>
        actors.Current.RequireIdentifiedActor().Kind == ActorKind.Human
        && await permissions.IsAllowedAsync(PersonnelPermissions.Manage, cancellationToken);

    private async Task<bool> IsExistingEmploymentRetryAsync(
        Guid personId,
        RecordExistingEmployment request,
        CancellationToken cancellationToken
    )
    {
        var retained = await db.Set<EmploymentPeriodRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(period => period.Id == request.RecordId, cancellationToken);
        if (retained is null)
            return false;
        if (
            retained.PersonId != personId
            || (retained.OriginalVerifiedStartOn ?? retained.StartOn) != request.StartOn
            || (retained.OriginalVerifiedSource ?? retained.ExistingSource) != request.Source
        )
            throw new PersonnelConflictException();

        return true;
    }
}
