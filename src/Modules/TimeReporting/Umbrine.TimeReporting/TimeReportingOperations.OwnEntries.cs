using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<TimeEntry> CreateDraftAsync(
        DateOnly month,
        CreateTimeEntry request,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        var person = await GetLinkedPersonAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(person.Id, month, cancellationToken);
        var drafts = await RecordDraftsAsync(person, period, [request], cancellationToken);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return drafts.Single();
    }

    /// <summary>Records ordinary drafts under the caller's already-held open-month lock.</summary>
    /// <remarks>The caller owns the transaction and flush. Attribution is validated for every date.</remarks>
    internal async Task<IReadOnlyList<TimeEntry>> RecordDraftsAsync(
        PersonnelDirectoryEntry person,
        ReportingMonth period,
        IReadOnlyList<CreateTimeEntry> requests,
        CancellationToken cancellationToken
    )
    {
        var report = RestorePeriod(person.Id, period);
        var actor = CurrentActor();
        foreach (var request in requests)
        {
            var details = await CreateDetailsAsync(person.Id, period, request, cancellationToken);
            report.RecordDraft(Guid.CreateVersion7(), details, actor);
        }

        var rows = report
            .Entries.Select(entry =>
                TimeEntryRecord.Create(
                    db.OrganizationId,
                    person.Id,
                    person.DisplayName,
                    period,
                    entry
                )
            )
            .ToArray();
        db.Entries.AddRange(rows);
        return rows.Select(ToOwnEntry).ToArray();
    }

    public async Task<TimeEntry> ReviseDraftAsync(
        DateOnly month,
        Guid entryId,
        ReviseTimeEntry request,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        var person = await GetLinkedPersonAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(person.Id, month, cancellationToken);
        var row =
            await OwnEntries(person.Id, period.FirstDate)
                .Include(entry => entry.History)
                .SingleOrDefaultAsync(entry => entry.Id == entryId, cancellationToken)
            ?? throw new TimeEntryNotFoundException();
        row.EnsureVersion(request.ExpectedVersion);

        if (row.Details.OriginalEntryId is not null)
            throw new TimeEntryConflictException();

        var details = await CreateDetailsAsync(
            person.Id,
            period,
            new(
                request.WorkDate,
                request.ProjectId,
                request.ArticleId,
                request.Hours,
                request.IsProvisional
            ),
            cancellationToken
        );
        var report = RestorePeriod(person.Id, period, row);
        ApplyTransition(() =>
            report.ReviseDraft(entryId, details, CurrentActor(), request.Clarification)
        );

        row.Apply(report.Entries.Single());
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToOwnEntry(row);
    }

    public async Task DiscardDraftAsync(
        DateOnly month,
        Guid entryId,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        var person = await GetLinkedPersonAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(person.Id, month, cancellationToken);
        // The database cascades removal of unused history. Runtime has no direct history deletion grant.
        var row =
            await OwnEntries(person.Id, period.FirstDate)
                .SingleOrDefaultAsync(entry => entry.Id == entryId, cancellationToken)
            ?? throw new TimeEntryNotFoundException();
        row.EnsureVersion(expectedVersion);

        if (row.ReallocationId is { } reallocationId)
        {
            var pair = await ReallocationEntries(person.Id, month, reallocationId)
                .ToArrayAsync(cancellationToken);
            var linked = RequireReallocationPair(pair, reallocationId);
            ApplyTransition(() => linked.Restore().EnsureDiscardable());
            db.Entries.RemoveRange(linked.Entries);
        }
        else
        {
            var report = RestorePeriod(person.Id, period, row);
            ApplyTransition(() => report.DiscardDraft(entryId));
            db.Entries.Remove(row);
        }

        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TimeEntry>> SubmitEntriesAsync(
        DateOnly month,
        TimeEntryBatch request,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        var person = await GetLinkedPersonAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(person.Id, month, cancellationToken);
        var rows = await LoadSelectedEntriesAsync(
            person.Id,
            period.FirstDate,
            request,
            cancellationToken
        );
        var ordinary = rows.Where(row => row.ReallocationId is null).ToArray();
        var allRows = ordinary.ToList();
        var today = await GetTodayAsync(cancellationToken);
        var actor = CurrentActor();
        if (ordinary.Length > 0)
        {
            var report = RestorePeriod(person.Id, period, ordinary);
            ApplyTransition(() =>
                report.SubmitEntries(ordinary.Select(row => row.Id).ToArray(), today, actor)
            );
            ApplySelectedEntries(ordinary, report);
        }

        foreach (
            var reallocationId in rows.Select(row => row.ReallocationId).OfType<Guid>().Distinct()
        )
        {
            var linked = await ReadReallocationAsync(
                person.Id,
                month,
                reallocationId,
                cancellationToken
            );
            var correction = linked.Restore();
            ApplyTransition(() => correction.Submit(today, actor));
            linked.Apply(correction);
            allRows.AddRange(linked.Entries);
        }

        foreach (
            var group in allRows
                .Where(row =>
                    row.Details.OriginalEntryId == null
                    || (row.ReallocationId != null && row.Details.Hours > 0)
                )
                .GroupBy(row => (row.Details.WorkDate, row.Details.Attribution.ProjectId))
        )
        {
            var project = await projects.FindProjectForWorkDateAsync(
                person.Id,
                group.Key.WorkDate,
                group.Key.ProjectId,
                cancellationToken
            );
            if (
                project is null
                || group.Any(row =>
                    !project.Articles.Any(article =>
                        article.Id == row.Details.Attribution.ArticleId
                    )
                )
            )
                throw new TimeReportingValidationException(
                    "time-reporting.entry.attribution-ineligible"
                );
        }

        var availableReviewers = (await personnel.ListAsync(cancellationToken))
            .Where(person => person.UserId is not null && person.IsAvailable)
            .Select(person => person.Id)
            .ToHashSet();
        foreach (
            var projectId in allRows.Select(row => row.Details.Attribution.ProjectId).Distinct()
        )
        {
            var reviewers = await projects.FindReviewersAsync(projectId, cancellationToken);
            if (
                reviewers is null
                || (
                    !availableReviewers.Contains(reviewers.PersonId.GetValueOrDefault())
                    && !availableReviewers.Contains(
                        reviewers.SubstitutePersonId.GetValueOrDefault()
                    )
                )
            )
                throw new TimeReportingValidationException(
                    "time-reporting.entry.reviewer-required"
                );
        }

        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return allRows.Select(ToOwnEntry).ToArray();
    }

    public async Task<IReadOnlyList<TimeEntry>> ConfirmProvisionalWorkAsync(
        DateOnly month,
        TimeEntryBatch request,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        var person = await GetLinkedPersonAsync(cancellationToken);
        var rows = await LoadSelectedEntriesAsync(
            person.Id,
            period.FirstDate,
            request,
            cancellationToken
        );
        var report = RestorePeriod(person.Id, period, rows);
        var today = await GetTodayAsync(cancellationToken);
        var actor = CurrentActor();
        ApplyTransition(() =>
            report.ConfirmUnchangedProvisionalWork(
                rows.Select(row => row.Id).ToArray(),
                today,
                actor
            )
        );

        ApplySelectedEntries(rows, report);
        await SaveAsync(cancellationToken);
        return rows.Select(ToOwnEntry).ToArray();
    }

    private IQueryable<TimeEntryRecord> OwnEntries(Guid personId, DateOnly month) =>
        db.Entries.Where(entry => entry.PersonId == personId && entry.MonthStart == month);

    private async Task<WorkEntryDetails> CreateDetailsAsync(
        Guid personId,
        ReportingMonth month,
        CreateTimeEntry request,
        CancellationToken cancellationToken
    )
    {
        if (!month.Contains(request.WorkDate))
            throw new TimeReportingValidationException("time-reporting.entry.work-date-invalid");

        var attribution = await ReadAttributionAsync(
            personId,
            request.WorkDate,
            request.ProjectId,
            request.ArticleId,
            cancellationToken
        );
        return new(request.WorkDate, attribution, request.Hours, request.IsProvisional);
    }

    private async Task<WorkAttribution> ReadAttributionAsync(
        Guid personId,
        DateOnly workDate,
        Guid projectId,
        Guid articleId,
        CancellationToken cancellationToken
    )
    {
        var project = await projects.FindProjectForWorkDateAsync(
            personId,
            workDate,
            projectId,
            cancellationToken
        );
        var article = project?.Articles.SingleOrDefault(item => item.Id == articleId);
        if (project is null || article is null)
            throw new TimeReportingValidationException(
                "time-reporting.entry.attribution-ineligible"
            );

        return new(project.Id, article.Id, project.Name, article.Name);
    }

    private async Task<TimeEntryRecord[]> LoadSelectedEntriesAsync(
        Guid personId,
        DateOnly month,
        TimeEntryBatch request,
        CancellationToken cancellationToken
    )
    {
        var ids = ReadEntrySelection(request);

        var rows = await OwnEntries(personId, month)
            .Where(entry => ids.Contains(entry.Id))
            .Include(entry => entry.History)
            .ToDictionaryAsync(entry => entry.Id, cancellationToken);
        if (rows.Count != ids.Length)
            throw new TimeEntryNotFoundException();

        foreach (var reference in request.Entries)
            rows[reference.EntryId].EnsureVersion(reference.ExpectedVersion);

        return ids.Select(id => rows[id]).ToArray();
    }

    private static Guid[] ReadEntrySelection(TimeEntryBatch request)
    {
        if (request.Entries is not { Length: > 0 } || request.Entries.Any(entry => entry is null))
            throw new TimeReportingValidationException("time-reporting.entry.selection-invalid");

        var ids = request.Entries.Select(entry => entry.EntryId).ToArray();
        if (ids.Distinct().Count() != ids.Length)
            throw new TimeReportingValidationException("time-reporting.entry.selection-invalid");

        return ids;
    }

    private static void ApplySelectedEntries(TimeEntryRecord[] rows, PersonReportingMonth report)
    {
        var byId = report.Entries.ToDictionary(entry => entry.Id);
        foreach (var row in rows)
            row.Apply(byId[row.Id]);
    }
}
