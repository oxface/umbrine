using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People : IPersonEmployment
{
    async Task<PersonEmploymentWorkspace> IPersonEmployment.GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        var person = await GetRequiredPersonAsync(personSlug, cancellationToken);
        return await GetEmploymentWorkspaceAsync(person, cancellationToken);
    }

    async Task<PersonEmploymentWorkspace> IPersonEmployment.RecordEndAsync(
        string personSlug,
        Guid periodId,
        RecordEmploymentEnd request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var person = await LockEmploymentPersonAsync(personSlug, cancellationToken);
        if (!await MayManageOffboardingAsync(person, cancellationToken))
            throw new AccessDeniedException();

        var period = await GetEmploymentPeriodAsync(person, periodId, cancellationToken);
        var change = period.RecordEnd(request);
        StageHistoryEntry(person, "employment.end-recorded", change);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetEmploymentWorkspaceAsync(person, cancellationToken);
    }

    private async Task<bool> MayManageOffboardingAsync(
        PersonRow person,
        CancellationToken cancellationToken
    )
    {
        var actor = actors.Current.RequireIdentifiedActor();
        return actor.Kind == ActorKind.Human
            && Guid.TryParse(actor.Id!.Value, out var userId)
            && !await PeopleQueries.IsSubjectAccountAsync(db, person.Id, userId, cancellationToken)
            && await permissions.IsAllowedAsync(OffboardingPermissions.Manage, cancellationToken)
            && await responsibilities.IsResponsibleHrAsync(person.Id, userId, cancellationToken);
    }

    private async Task<PersonEmploymentWorkspace> GetEmploymentWorkspaceAsync(
        PersonRow person,
        CancellationToken cancellationToken
    )
    {
        var canRecordEnd = await MayManageOffboardingAsync(person, cancellationToken);
        var periods = await db.Set<EmploymentPeriodRow>()
            .AsNoTracking()
            .Where(item => item.PersonId == person.Id)
            .OrderByDescending(item => item.StartOn)
            .ThenByDescending(item => item.Id)
            .Select(item => new PersonEmploymentPeriod(
                item.Id,
                item.StartOn,
                item.EndOn,
                canRecordEnd ? item.DepartureReason : null,
                item.ExistingSource
            ))
            .ToArrayAsync(cancellationToken);
        var canRecordExisting =
            person.RecordedProfile is not null
            && periods.All(period => period.EndOn.HasValue)
            && await MayRecordExistingEmploymentAsync(cancellationToken);
        if (canRecordExisting && periods.Length > 0)
        {
            var today = await GetEmploymentBusinessDateAsync(cancellationToken);
            canRecordExisting = periods.All(period => period.EndOn < today);
        }

        if (periods.All(period => period.ExistingSource is null))
            return new(periods, canRecordEnd, canRecordExisting, false, []);

        var correctionAuthority = await GetCorrectionAuthorityAsync(person, cancellationToken);
        var pendingCorrections = await GetPendingCorrectionsAsync(
            person,
            correctionAuthority,
            cancellationToken
        );
        return new(
            periods,
            canRecordEnd,
            canRecordExisting,
            correctionAuthority.CanPropose,
            pendingCorrections
        );
    }
}
