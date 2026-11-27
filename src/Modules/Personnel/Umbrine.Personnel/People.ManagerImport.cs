using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Imports;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.ReportingLines;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    private async Task<BaselineImportPreview> ImportManagersAsync(
        string csv,
        string? revision,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanImportRelationshipsAsync(
            PersonnelPermissions.ManageReportingLines,
            cancellationToken
        );
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ReportingLineChangeLock.AcquireAsync(db, cancellationToken);

        var (rows, results) = DatedRelationshipImportRow.Read(
            csv,
            "manager_assignment_source_key_v1",
            "manager_source_key"
        );
        var people = await ReadImportedPeopleAsync(
            rows.SelectMany(row => new[] { row.PersonKey, row.TargetKey }).Distinct().ToArray(),
            cancellationToken
        );
        var ids = rows.Where(row => people.ContainsKey(row.PersonKey))
            .Select(row => people[row.PersonKey].Id)
            .Distinct()
            .ToArray();
        var keys = rows.Select(row => row.SourceKey).ToArray();
        var owners = await db
            .ReportingLines.AsNoTracking()
            .Where(item => item.ImportSourceKey != null && keys.Contains(item.ImportSourceKey))
            .ToDictionaryAsync(
                item => item.ImportSourceKey!,
                item => item.PersonId,
                cancellationToken
            );
        var query = db
            .ReportingTimelines.Include(item => item.Periods)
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
        var oldManagerIds = timelines
            .Values.SelectMany(item => item.Periods)
            .Select(item => item.ManagerId)
            .Distinct()
            .ToArray();
        var previousManagers = await ReportingPeople(
                RecordedPeopleForReporting().Where(item => oldManagerIds.Contains(item.Id))
            )
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var from = rows.Length == 0 ? DateOnly.MaxValue : rows.Min(row => row.StartsOn);
        var outside = await db
            .ReportingLines.AsNoTracking()
            .Where(item =>
                !ids.Contains(item.PersonId)
                && item.CancelledAt == null
                && (item.EndsOn == null || item.EndsOn >= from)
            )
            .OrderBy(item => item.Id)
            .ToArrayAsync(cancellationToken);

        var changes = new List<ManagerImportChange>();
        foreach (var row in rows)
        {
            try
            {
                var person = ReadImportSubject(row, people, owners);
                if (!people.TryGetValue(row.TargetKey, out var manager))
                    throw new PersonnelValidationException("import.relationship-manager-missing");

                if (!timelines.TryGetValue(person.Id, out var timeline))
                {
                    timeline = new(person.OrganizationId, person.Id);
                    timelines.Add(person.Id, timeline);
                }

                var audit = timeline.Import(
                    row.SourceKey,
                    new(manager.Id, manager.Slug, manager.RecordedProfile!.DisplayName),
                    row.StartsOn,
                    row.EndsOn,
                    previousManagers
                );
                changes.Add(new(row, person, timeline, audit));
            }
            catch (PersonnelValidationException error)
            {
                results.Add(row.Error(error.Code));
            }
        }

        var graph = new ReportingLineGraph(
            outside.Concat(
                timelines
                    .Values.SelectMany(item => item.Periods)
                    .Where(item => item.CancelledAt is null)
            )
        );
        foreach (var change in changes)
        {
            var (row, person, timeline, audit) = change;
            results.Add(
                timeline.ImportedPeriodOverlaps(audit.After)
                    ? row.Error("import.relationship-manager-overlap")
                : graph.WouldCreateCycle(
                    person.Id,
                    audit.After.Manager.Id,
                    new(row.StartsOn, row.EndsOn)
                )
                    ? row.Error("personnel.reporting-line.cycle")
                : row.Result(
                    person.RecordedProfile!.DisplayName,
                    audit.After.Manager.DisplayName,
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
                People = people
                    .Values.OrderBy(item => item.Id)
                    .Select(item => new { item.Id, item.Version }),
                Timelines = versions,
                OtherLines = outside.Select(item => new
                {
                    item.Id,
                    item.PersonId,
                    item.ManagerId,
                    item.StartsOn,
                    item.EndsOn,
                }),
            }
        );
        if (revision is null)
            return preview;

        EnsureImportVersion(preview, revision);
        foreach (
            var timeline in timelines.Values.Where(item => !existingIds.Contains(item.PersonId))
        )
            db.ReportingTimelines.Add(timeline);

        var changed = changes.Where(item => item.Audit.Before != item.Audit.After).ToArray();
        foreach (var change in changed)
            StageHistoryEntry(
                change.Person,
                "person.manager-imported",
                new PersonManagerImportedV1(change.Row.SourceKey, change.Audit)
            );

        foreach (var timeline in changed.Select(item => item.Timeline).Distinct())
            await onboardingManagerResults.ObserveTimelineAsync(timeline, cancellationToken);

        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return preview;
    }

    private sealed record ManagerImportChange(
        DatedRelationshipImportRow Row,
        PersonRow Person,
        PersonReportingTimeline Timeline,
        PersonReportingLineChangedV1 Audit
    );
}
