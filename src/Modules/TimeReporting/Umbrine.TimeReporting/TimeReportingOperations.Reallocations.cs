using Microsoft.EntityFrameworkCore;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<IReadOnlyList<TimeEntry>> CreateReallocationAsync(
        DateOnly month,
        CreateWorkReallocation request,
        CancellationToken cancellationToken
    )
    {
        var period = await ReadAdjustmentMonthAsync(month, cancellationToken);
        var person = await GetLinkedPersonAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(person.Id, month, cancellationToken);

        var (source, destination) = await ReadReallocationDetailsAsync(
            RestorePeriod(person.Id, period),
            request,
            cancellationToken
        );
        var id = Guid.CreateVersion7();
        var reallocation = WorkReallocation.Draft(
            id,
            Guid.CreateVersion7(),
            source,
            destination,
            CurrentActor()
        );
        var rows = new ReallocationRows(
            TimeEntryRecord.Create(
                db.OrganizationId,
                person.Id,
                person.DisplayName,
                period,
                reallocation.Source,
                id
            ),
            TimeEntryRecord.Create(
                db.OrganizationId,
                person.Id,
                person.DisplayName,
                period,
                reallocation.Destination,
                id
            )
        );
        db.Entries.AddRange(rows.Entries);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return rows.Entries.Select(ToOwnEntry).ToArray();
    }

    public async Task<IReadOnlyList<TimeEntry>> ReviseReallocationAsync(
        DateOnly month,
        Guid reallocationId,
        ReviseWorkReallocation request,
        CancellationToken cancellationToken
    )
    {
        var period = ReadMonth(month);
        var person = await GetLinkedPersonAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockOpenMonthAsync(person.Id, month, cancellationToken);
        var rows = await ReadReallocationAsync(person.Id, month, reallocationId, cancellationToken);
        rows.Source.EnsureVersion(request.ExpectedVersion);
        var originalId = rows.Source.Details.OriginalEntryId!.Value;
        var (source, destination) = await ReadReallocationDetailsAsync(
            RestorePeriod(person.Id, period),
            new(originalId, request.ProjectId, request.ArticleId, request.Hours, request.Reason),
            cancellationToken,
            reallocationId
        );

        var reallocation = rows.Restore();
        ApplyTransition(() => reallocation.Revise(source, destination, CurrentActor()));
        rows.Apply(reallocation);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return rows.Entries.Select(ToOwnEntry).ToArray();
    }

    private async Task<(
        WorkEntryDetails Source,
        WorkEntryDetails Destination
    )> ReadReallocationDetailsAsync(
        PersonReportingMonth period,
        CreateWorkReallocation request,
        CancellationToken cancellationToken,
        Guid? revisedId = null
    )
    {
        if (request.Hours <= 0)
            throw new TimeReportingValidationException("time-reporting.reallocation.hours-invalid");

        var (original, reference) = await ReadClosedWorkAsync(
            period,
            request.OriginalEntryId,
            cancellationToken
        );
        var source = WorkEntryDetails.Adjust(
            reference,
            original.Details.Attribution,
            -request.Hours,
            request.Reason
        );
        var (_, sourceChange) = await ReadAdjustmentChangesAsync(
            original,
            revisedId,
            cancellationToken
        );
        PersonReportingMonth.EnsureValidCorrectedHours(
            original.Details.Hours,
            sourceChange,
            source.Hours
        );

        var attribution = await ReadAttributionAsync(
            period.PersonId,
            reference.ActualWorkDate,
            request.ProjectId,
            request.ArticleId,
            cancellationToken
        );
        return (
            source,
            WorkEntryDetails.Adjust(reference, attribution, request.Hours, request.Reason)
        );
    }

    private async Task<ReallocationRows> ReadReallocationAsync(
        Guid personId,
        DateOnly month,
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var rows = await ReallocationEntries(personId, month, id)
            .Include(row => row.History)
            .ToArrayAsync(cancellationToken);
        return RequireReallocationPair(rows, id);
    }

    private IQueryable<TimeEntryRecord> ReallocationEntries(
        Guid personId,
        DateOnly month,
        Guid id
    ) => OwnEntries(personId, month).Where(row => row.ReallocationId == id);

    private static ReallocationRows RequireReallocationPair(TimeEntryRecord[] rows, Guid id)
    {
        if (rows.Length != 2)
            throw new TimeEntryNotFoundException();

        return new(rows.Single(row => row.Id == id), rows.Single(row => row.Id != id));
    }

    private sealed record ReallocationRows(TimeEntryRecord Source, TimeEntryRecord Destination)
    {
        internal TimeEntryRecord[] Entries => [Source, Destination];

        internal WorkReallocation Restore() =>
            WorkReallocation.Restore(Source.Restore(), Destination.Restore());

        internal void Apply(WorkReallocation reallocation)
        {
            Source.Apply(reallocation.Source);
            Destination.Apply(reallocation.Destination);
        }
    }
}
