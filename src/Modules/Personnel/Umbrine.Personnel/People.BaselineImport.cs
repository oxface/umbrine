using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    public async Task<BaselineImportPreview> PreviewAsync(
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        var (preview, _) = await PrepareProfileImportAsync(
            db.People.AsNoTracking(),
            request.Csv,
            cancellationToken
        );
        return preview;
    }

    public async Task<BaselineImportPreview> ApplyAsync(
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var (preview, changes) = await PrepareProfileImportAsync(
            db.People,
            request.Csv,
            cancellationToken
        );
        if (preview.Revision is null || preview.Revision != request.Revision)
            throw new PersonnelConflictException();

        foreach (var change in changes)
        {
            var before = change.Person?.RecordedProfile;
            var person = change.Person;
            if (person is null)
            {
                person = new PersonRow
                {
                    OrganizationId = db.RequiredOrganization,
                    Id = Guid.CreateVersion7(clock.GetUtcNow()),
                    Slug = CreatePersonSlug(change.Profile.DisplayName),
                    ImportSourceKey = change.SourceKey,
                    DraftProfile = change.Profile,
                    RecordedProfile = change.Profile,
                };
                db.People.Add(person);
            }
            else
            {
                person.RecordedProfile = person.DraftProfile = change.Profile;
                person.Version++;
            }

            StageHistoryEntry(
                person,
                "person.profile-imported",
                new PersonProfileImportedV1(
                    person.Version,
                    change.SourceKey,
                    before,
                    change.Profile
                )
            );
        }

        try
        {
            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "ux_people_import_source_key",
                    }
            )
        {
            throw new PersonnelConflictException();
        }

        return preview;
    }

    private async Task<(
        BaselineImportPreview Preview,
        IReadOnlyList<ProfileImportChange> Changes
    )> PrepareProfileImportAsync(
        IQueryable<PersonRow> query,
        string csv,
        CancellationToken cancellationToken
    )
    {
        var input = BaselineCsv.Read(csv, "person_source_key_v1", "display_name", "contact_email");
        var keys = input.Rows.Select(item => item.SourceKey).ToArray();
        var people = await query
            .IgnoreAutoIncludes()
            .Where(person =>
                person.ImportSourceKey != null && keys.Contains(person.ImportSourceKey)
            )
            .ToDictionaryAsync(person => person.ImportSourceKey!, cancellationToken);
        var results = input.Errors.ToList();
        var changes = new List<ProfileImportChange>();
        foreach (var row in input.Rows)
        {
            var name = row.Fields[1].Trim();
            var email = row.Fields[2].Trim();
            try
            {
                var profile = ReadRecordedProfile(ValidateAndNormalizeProfile(new(name, email)));
                var existing = people.GetValueOrDefault(row.SourceKey);
                var action = ReadProfileImportAction(existing, profile);
                results.Add(
                    new(
                        row.Record,
                        row.SourceKey,
                        profile.DisplayName,
                        profile.ContactEmail,
                        action
                    )
                );
                if (action is BaselineImportAction.Create or BaselineImportAction.Update)
                    changes.Add(new(row.SourceKey, existing, profile));
            }
            catch (PersonnelValidationException error)
            {
                results.Add(BaselineCsv.Invalid(row.Record, error.Code, row.SourceKey));
            }
        }

        var state = input
            .Rows.Select(row => new
            {
                row.SourceKey,
                Id = people.GetValueOrDefault(row.SourceKey)?.Id,
                Version = people.GetValueOrDefault(row.SourceKey)?.Version,
            })
            .ToArray();
        return (BaselineCsv.Preview(csv, results, new { db.RequiredOrganization, state }), changes);
    }

    private static BaselineImportAction ReadProfileImportAction(
        PersonRow? existing,
        PersonProfile profile
    )
    {
        if (existing is null)
            return BaselineImportAction.Create;

        if (existing.RecordedProfile == profile)
            return BaselineImportAction.Unchanged;

        if (existing.RecordedProfile != existing.DraftProfile)
            throw new PersonnelValidationException("import.person-unapplied-draft");

        return BaselineImportAction.Update;
    }

    private sealed record ProfileImportChange(
        string SourceKey,
        PersonRow? Person,
        PersonProfile Profile
    );
}
