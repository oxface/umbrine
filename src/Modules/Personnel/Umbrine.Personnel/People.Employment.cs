using System.Data;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People : IConfirmedHireEmployment
{
    async Task<EmploymentPeriod?> IConfirmedHireEmployment.FindAsync(
        Guid sourceId,
        CancellationToken cancellationToken
    ) => (await FindEmploymentAsync(sourceId, cancellationToken))?.Period;

    public async Task<IReadOnlyList<Guid>> FindRecordedSourceIdsAsync(
        IReadOnlyList<Guid> sourceIds,
        CancellationToken cancellationToken
    )
    {
        _ = await permissions.ListMineAsync(cancellationToken);
        if (sourceIds.Count == 0)
            return [];

        return await db.Set<EmploymentPeriodRow>()
            .AsNoTracking()
            .Where(period => period.SourceId.HasValue && sourceIds.Contains(period.SourceId.Value))
            .Select(period => period.SourceId!.Value)
            .ToArrayAsync(cancellationToken);
    }

    private sealed record RecordedHire(EmploymentPeriod Period, DateOnly OriginalStartOn);

    private async Task<RecordedHire?> FindEmploymentAsync(
        Guid sourceId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        return await (
            from period in db.Set<EmploymentPeriodRow>().AsNoTracking()
            join person in db.People.AsNoTracking() on period.PersonId equals person.Id
            where period.SourceId == sourceId
            select new RecordedHire(
                new EmploymentPeriod(period.Id, person.Slug, period.StartOn),
                period.ConfirmedStartOn ?? period.StartOn
            )
        ).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<EmploymentPeriod> RecordAsync(
        ConfirmedHireSource source,
        string? existingPersonSlug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );
            var existing = await FindEmploymentAsync(source.SourceId, cancellationToken);
            if (existing is not null)
            {
                if (
                    source.StartOn != existing.OriginalStartOn
                    || existingPersonSlug is not null
                        && existingPersonSlug != existing.Period.PersonSlug
                )
                    throw new PersonnelConflictException();

                return existing.Period;
            }

            var person = existingPersonSlug is null
                ? CreateHirePerson(source.ReviewedProfile)
                : await GetRequiredPersonAsync(existingPersonSlug, cancellationToken);
            if (person.RecordedProfile is null)
                throw new PersonnelValidationException("personnel.employment.person-not-applied");
            await EnsureEmploymentCanStartAsync(person.Id, source.StartOn, cancellationToken);

            var period = EmploymentPeriodRow.FromConfirmedHire(
                db.RequiredOrganization,
                person.Id,
                Guid.CreateVersion7(clock.GetUtcNow()),
                source
            );
            db.Add(period);
            StageHistoryEntry(
                person,
                "employment.confirmed-hire-recorded",
                new EmploymentRecordedV1(period.Id, source.SourceId, source.StartOn)
            );
            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(period.Id, person.Slug, period.StartOn);
        }
        catch (Exception error) when (IsEmploymentWriteConflict(error))
        {
            db.ChangeTracker.Clear();
            var retained = await FindEmploymentAsync(source.SourceId, cancellationToken);
            if (
                retained is not null
                && retained.OriginalStartOn == source.StartOn
                && (existingPersonSlug is null || retained.Period.PersonSlug == existingPersonSlug)
            )
                return retained.Period;

            throw new PersonnelConflictException();
        }
    }

    private async Task EnsureEmploymentCanStartAsync(
        Guid personId,
        DateOnly startOn,
        CancellationToken cancellationToken
    )
    {
        var endDates = await db.Set<EmploymentPeriodRow>()
            .Where(period => period.PersonId == personId)
            .Select(period => period.EndOn)
            .ToArrayAsync(cancellationToken);
        if (!CanStartEmployment(endDates, startOn))
            throw new PersonnelConflictException();
    }

    private static bool CanStartEmployment(IEnumerable<DateOnly?> endDates, DateOnly startOn) =>
        endDates.All(endOn => endOn.HasValue && endOn.Value < startOn);

    private static bool IsEmploymentWriteConflict(Exception error) =>
        error.GetBaseException()
            is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
                    or PostgresErrorCodes.SerializationFailure
            };

    private PersonRow CreateHirePerson(PersonProfile reviewed)
    {
        var profile = ValidateAndNormalizeProfile(reviewed);
        if (string.IsNullOrWhiteSpace(profile.DisplayName))
            throw new PersonnelValidationException("personnel.profile.name-required");
        if (
            profile.ContactEmail is { Length: > 0 } email
            && (
                !MailAddress.TryCreate(email, out var parsed)
                || !string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase)
                || !parsed.Host.Contains('.', StringComparison.Ordinal)
            )
        )
            throw new PersonnelValidationException("personnel.profile.email-invalid");

        var person = new PersonRow
        {
            OrganizationId = db.RequiredOrganization,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            Slug = CreatePersonSlug(profile.DisplayName),
            DraftProfile = profile,
            RecordedProfile = profile,
        };
        db.People.Add(person);
        StageHistoryEntry(person, "person.created", new PersonCreatedV1(person.Version, profile));
        StageHistoryEntry(
            person,
            "person.profile-applied",
            new PersonProfileAppliedV1(person.Version, profile)
        );
        return person;
    }
}
