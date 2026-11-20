using System.Data;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People : IConfirmedHireEmployment
{
    Task<EmploymentPeriod?> IConfirmedHireEmployment.FindAsync(
        Guid sourceId,
        CancellationToken cancellationToken
    ) => FindEmploymentAsync(sourceId, cancellationToken);

    private async Task<EmploymentPeriod?> FindEmploymentAsync(
        Guid sourceId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        return await (
            from period in db.Set<EmploymentPeriodRow>().AsNoTracking()
            join person in db.People.AsNoTracking() on period.PersonId equals person.Id
            where period.SourceId == sourceId
            select new EmploymentPeriod(period.Id, person.Slug, period.StartOn)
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
                    source.StartOn != existing.StartOn
                    || existingPersonSlug is not null && existingPersonSlug != existing.PersonSlug
                )
                    throw new PersonnelConflictException();

                return existing;
            }

            var person = existingPersonSlug is null
                ? CreateHirePerson(source.ReviewedProfile)
                : await GetRequiredPersonAsync(existingPersonSlug, cancellationToken);
            if (person.RecordedProfile is null)
                throw new PersonnelValidationException("personnel.employment.person-not-applied");
            if (
                await db.Set<EmploymentPeriodRow>()
                    .AnyAsync(
                        x =>
                            x.PersonId == person.Id
                            && (x.EndOn == null || x.EndOn >= source.StartOn),
                        cancellationToken
                    )
            )
                throw new PersonnelConflictException();

            var period = new EmploymentPeriodRow
            {
                OrganizationId = db.RequiredOrganization,
                PersonId = person.Id,
                Id = Guid.CreateVersion7(clock.GetUtcNow()),
                SourceId = source.SourceId,
                StartOn = source.StartOn,
            };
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
        catch (Exception error)
            when (error.GetBaseException()
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation
                            or PostgresErrorCodes.SerializationFailure
                    }
            )
        {
            db.ChangeTracker.Clear();
            var retained = await FindEmploymentAsync(source.SourceId, cancellationToken);
            if (
                retained is not null
                && retained.StartOn == source.StartOn
                && (existingPersonSlug is null || retained.PersonSlug == existingPersonSlug)
            )
                return retained;

            throw new PersonnelConflictException();
        }
    }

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
