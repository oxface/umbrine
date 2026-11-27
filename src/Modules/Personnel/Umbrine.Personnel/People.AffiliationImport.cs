using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Affiliations;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Imports;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    private async Task<BaselineImportPreview> ImportAffiliationsAsync(
        string csv,
        string? revision,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanImportRelationshipsAsync(
            PersonnelPermissions.ManageAffiliations,
            cancellationToken
        );
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockAffiliationChangesAsync(cancellationToken);

        var (rows, results) = DatedRelationshipImportRow.Read(
            csv,
            "affiliation_source_key_v1",
            "structure_source_key"
        );
        var subjects = await ReadImportedPeopleAsync(
            rows.Select(row => row.PersonKey).Distinct().ToArray(),
            cancellationToken
        );
        var ids = subjects.Values.Select(person => person.Id).ToArray();
        var keys = rows.Select(row => row.SourceKey).ToArray();
        var owners = await db
            .Affiliations.AsNoTracking()
            .Where(item => item.ImportSourceKey != null && keys.Contains(item.ImportSourceKey))
            .ToDictionaryAsync(
                item => item.ImportSourceKey!,
                item => item.PersonId,
                cancellationToken
            );
        var targets = await importedStructure.ResolveAsync(
            rows.Select(row => row.TargetKey).Distinct().ToArray(),
            cancellationToken
        );
        var definitions = targets.ToDictionary(item => item.SourceKey, item => item.Definition);
        var query = db
            .AffiliationTimelines.Include(item => item.Periods)
            .Where(item => ids.Contains(item.PersonId));
        var timelines = await (revision is null ? query.AsNoTracking() : query).ToDictionaryAsync(
            item => item.PersonId,
            cancellationToken
        );
        var versions = timelines
            .Values.OrderBy(item => item.PersonId)
            .Select(item => new { item.PersonId, item.Version })
            .ToArray();
        var existingIds = timelines.Keys.ToHashSet();

        var changes = new List<AffiliationImportChange>();
        foreach (var row in rows)
        {
            try
            {
                var person = ReadImportSubject(row, subjects, owners);
                if (
                    !definitions.TryGetValue(row.TargetKey, out var definition)
                    || definition.ArchivedAt is not null
                )
                    throw new PersonnelValidationException(
                        "import.relationship-definition-missing"
                    );

                if (!timelines.TryGetValue(person.Id, out var timeline))
                {
                    timeline = new(person.OrganizationId, person.Id);
                    timelines.Add(person.Id, timeline);
                }

                var audit = timeline.Import(
                    row.SourceKey,
                    ToImportAffiliationDefinition(definition),
                    row.StartsOn,
                    row.EndsOn
                );
                changes.Add(new(row, person, timeline, audit));
            }
            catch (PersonnelValidationException error)
            {
                results.Add(row.Error(error.Code));
            }
        }

        foreach (var change in changes)
        {
            var (row, person, timeline, audit) = change;
            results.Add(
                timeline.ImportedPeriodOverlaps(audit.After)
                    ? row.Error("personnel.affiliation.overlap")
                    : row.Result(
                        person.RecordedProfile!.DisplayName,
                        audit.DefinitionName,
                        ImportAction(audit.Before, audit.After)
                    )
            );
        }

        var preview = BaselineCsv.Preview(
            csv,
            results,
            new
            {
                db.RequiredOrganization,
                People = subjects
                    .Values.OrderBy(item => item.Id)
                    .Select(item => new { item.Id, item.Version }),
                Definitions = targets.OrderBy(item => item.SourceKey, StringComparer.Ordinal),
                Timelines = versions,
            }
        );
        if (revision is null)
            return preview;

        EnsureImportVersion(preview, revision);
        foreach (
            var timeline in timelines.Values.Where(item => !existingIds.Contains(item.PersonId))
        )
            db.AffiliationTimelines.Add(timeline);

        foreach (var change in changes.Where(item => item.Audit.Before != item.Audit.After))
            StageHistoryEntry(
                change.Person,
                "person.affiliation-imported",
                new PersonAffiliationImportedV1(change.Row.SourceKey, change.Audit)
            );

        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return preview;
    }

    private static PersonAffiliationDefinition ToImportAffiliationDefinition(
        StructureDefinition definition
    ) =>
        new(
            definition.Id,
            definition.Name,
            definition.Kind == StructureDefinitionKind.Location
                ? PersonAffiliationKind.Location
                : PersonAffiliationKind.Unit,
            null,
            false,
            definition.Kind == StructureDefinitionKind.BusinessUnit
        );

    private sealed record AffiliationImportChange(
        DatedRelationshipImportRow Row,
        PersonRow Person,
        PersonAffiliationTimeline Timeline,
        PersonAffiliationChangedV1 Audit
    );
}
