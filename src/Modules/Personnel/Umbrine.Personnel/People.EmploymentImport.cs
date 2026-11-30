using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People : IPersonnelEmploymentImport
{
    async Task<BaselineImportPreview> IPersonnelEmploymentImport.PreviewAsync(
        PreviewBaselineImport request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanImportEmploymentAsync(cancellationToken);
        var (preview, _) = await PrepareEmploymentImportAsync(request.Csv, cancellationToken);
        return preview;
    }

    async Task<BaselineImportPreview> IPersonnelEmploymentImport.ApplyAsync(
        ApplyBaselineImport request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanImportEmploymentAsync(cancellationToken);

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );
            var (preview, changes) = await PrepareEmploymentImportAsync(
                request.Csv,
                cancellationToken
            );
            EnsureImportVersion(preview, request.Revision);

            foreach (var change in changes)
                StageExistingEmployment(
                    change.Person,
                    new(Guid.CreateVersion7(clock.GetUtcNow()), change.StartsOn, change.Source)
                );

            await SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return preview;
        }
        catch (Exception error) when (IsEmploymentWriteConflict(error))
        {
            db.ChangeTracker.Clear();
            throw new PersonnelConflictException();
        }
    }

    private async Task EnsureCanImportEmploymentAsync(CancellationToken cancellationToken)
    {
        if (!await MayRecordExistingEmploymentAsync(cancellationToken))
            throw new AccessDeniedException();
    }

    private async Task<(
        BaselineImportPreview Preview,
        IReadOnlyList<EmploymentImportChange> Changes
    )> PrepareEmploymentImportAsync(string csv, CancellationToken cancellationToken)
    {
        var input = BaselineCsv.Read(
            csv,
            "person_source_key_v1",
            "starts_on",
            "verification_source"
        );
        var people = await ReadImportedPeopleAsync(
            input.Rows.Select(row => row.SourceKey).ToArray(),
            cancellationToken
        );
        var ids = people.Values.Select(person => person.Id).ToArray();
        var periods = await db.Set<EmploymentPeriodRow>()
            .AsNoTracking()
            .Where(period => ids.Contains(period.PersonId))
            .OrderBy(period => period.Id)
            .Select(period => new
            {
                period.PersonId,
                period.Id,
                period.StartOn,
                period.EndOn,
                period.ExistingSource,
                period.OriginalVerifiedStartOn,
                period.OriginalVerifiedSource,
            })
            .ToArrayAsync(cancellationToken);
        var recorded = periods.ToLookup(period => period.PersonId);
        var today = await GetEmploymentBusinessDateAsync(cancellationToken);
        var results = input.Errors.ToList();
        var changes = new List<EmploymentImportChange>();

        foreach (var row in input.Rows)
        {
            try
            {
                if (!people.TryGetValue(row.SourceKey, out var person))
                    throw new PersonnelValidationException("import.relationship-person-missing");

                var (startOn, source) = ReadVerifiedEmploymentFields(row.Fields[1], row.Fields[2]);
                var timeline = recorded[person.Id];
                var match =
                    timeline.FirstOrDefault(period =>
                        period.StartOn == startOn && period.ExistingSource == source
                    )
                    ?? timeline.FirstOrDefault(period =>
                        period.OriginalVerifiedStartOn == startOn
                        && period.OriginalVerifiedSource == source
                    );
                if (match is null)
                {
                    if (startOn > today)
                        throw new PersonnelValidationException(
                            "personnel.employment.existing-start-in-future"
                        );
                    if (!CanStartEmployment(timeline.Select(period => period.EndOn), startOn))
                        throw new PersonnelValidationException("import.employment-period-conflict");

                    changes.Add(new(person, startOn, source));
                }

                results.Add(
                    new(
                        row.Record,
                        row.SourceKey,
                        person.RecordedProfile!.DisplayName,
                        FormattableString.Invariant(
                            $"{(match?.StartOn ?? startOn):yyyy-MM-dd} – {match?.EndOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "…"}"
                        ),
                        match is null ? BaselineImportAction.Create : BaselineImportAction.Unchanged
                    )
                );
            }
            catch (PersonnelValidationException error)
            {
                results.Add(BaselineCsv.Invalid(row.Record, error.Code, row.SourceKey));
            }
        }

        var preview = BaselineCsv.Preview(
            csv,
            results,
            new
            {
                db.RequiredOrganization,
                People = people
                    .Values.OrderBy(person => person.Id)
                    .Select(person => new { person.Id, person.Version }),
                Periods = periods,
            }
        );
        return (preview, changes);
    }

    private static (
        DateOnly StartsOn,
        ExistingEmploymentSource Source
    ) ReadVerifiedEmploymentFields(string date, string source)
    {
        if (
            !DateOnly.TryParseExact(
                date.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var startOn
            )
            || startOn == default
        )
            throw new PersonnelValidationException("import.employment-date-format");

        var sourceName = source.Trim();
        if (
            !Enum.TryParse<ExistingEmploymentSource>(sourceName, out var verificationSource)
            || Enum.GetName(verificationSource) != sourceName
        )
            throw new PersonnelValidationException("import.employment-source-invalid");

        return (startOn, verificationSource);
    }

    private sealed record EmploymentImportChange(
        PersonRow Person,
        DateOnly StartsOn,
        ExistingEmploymentSource Source
    );
}
