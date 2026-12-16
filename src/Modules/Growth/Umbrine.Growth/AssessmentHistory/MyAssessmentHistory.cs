using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.AssessmentHistory;

internal sealed class MyAssessmentHistory(
    GrowthDbContext db,
    RoadmapAuthorization authorization,
    GrowthAudit audit,
    TimeProvider clock
) : IMyAssessmentHistory
{
    public async Task<PagedResult<HistoricalAssessmentSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        var offset = page.Offset;
        var query = db
            .HistoricalAssessments.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => x.PersonId == person.Id);
        var count = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.AsOf)
            .ThenByDescending(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new HistoricalAssessmentSummary(
                x.Slug,
                x.Version,
                x.Title,
                x.AsOf,
                x.State,
                x.SourceSha256
            ))
            .ToArrayAsync(cancellationToken);
        return new(items, page.PageIndex, page.PageSize, count);
    }

    public async Task<HistoricalAssessmentDetail> CreateAsync(CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = HistoricalAssessment.Create(
            db.RequiredOrganization,
            person.Id,
            clock.GetUtcNow()
        );
        db.HistoricalAssessments.Add(row);
        audit.Stage(
            "historical-assessment",
            row.Id,
            row.Version,
            "historical-assessment.created",
            new HistoricalAssessmentAuditSnapshot(row.ToDetail(), null)
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return row.ToDetail();
    }

    public async Task<HistoricalAssessmentDetail> GetAsync(
        string slug,
        CancellationToken cancellationToken
    ) => (await GetRequiredAsync(slug, cancellationToken)).ToDetail();

    public async Task<HistoricalAssessmentDetail> SaveAsync(
        string slug,
        SaveHistoricalAssessment request,
        CancellationToken cancellationToken
    )
    {
        var row = await GetRequiredAsync(slug, cancellationToken);
        return await ChangeAsync(
            row,
            () =>
                row.Save(
                    request.Content,
                    request.ExpectedVersion,
                    DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)
                ),
            "historical-assessment.saved",
            null,
            cancellationToken
        );
    }

    public async Task<HistoricalAssessmentDetail> RecordAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        var row = await GetRequiredAsync(slug, cancellationToken);
        return await ChangeAsync(
            row,
            () => row.Record(expectedVersion, clock.GetUtcNow()),
            "historical-assessment.recorded",
            null,
            cancellationToken
        );
    }

    public async Task<HistoricalAssessmentDetail> CorrectAsync(
        string slug,
        CorrectHistoricalAssessment request,
        CancellationToken cancellationToken
    )
    {
        var row = await GetRequiredAsync(slug, cancellationToken);
        return await ChangeAsync(
            row,
            () => row.Correct(request),
            "historical-assessment.correction-started",
            request.Reason,
            cancellationToken
        );
    }

    public async Task<PagedResult<HistoricalAssessmentHistorySummary>> HistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var id = await GetRequiredIdAsync(slug, cancellationToken);
        var history = await audit.SummariesAsync(
            "historical-assessment",
            id,
            page,
            cancellationToken
        );

        return new(
            history
                .Items.Select(entry => new HistoricalAssessmentHistorySummary(
                    entry.Id,
                    entry.OccurredAt,
                    entry.ActorId,
                    entry.Action
                ))
                .ToArray(),
            history.PageIndex,
            history.PageSize,
            history.TotalCount
        );
    }

    public async Task<HistoricalAssessmentHistoryEntry> HistoryEntryAsync(
        string slug,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        var id = await GetRequiredIdAsync(slug, cancellationToken);
        var entry = await audit.EntryAsync("historical-assessment", id, entryId, cancellationToken);
        var snapshot = entry
            .Details.GetProperty("Snapshot")
            .Deserialize<HistoricalAssessmentAuditSnapshot>()!;

        return new(
            entry.Id,
            entry.OccurredAt,
            entry.ActorId,
            entry.Action,
            snapshot.Record,
            snapshot.Reason
        );
    }

    private async Task<HistoricalAssessment> GetRequiredAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        return await db
            .HistoricalAssessments.AsSplitQuery()
            .SingleOrDefaultAsync(x => x.PersonId == person.Id && x.Slug == slug, cancellationToken)
            ?? throw new GrowthNotFoundException();
    }

    /// <summary>Applies the same own-source admission as <see cref="GetRequiredAsync"/> without loading the source text.</summary>
    private async Task<Guid> GetRequiredIdAsync(string slug, CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        return await db
            .HistoricalAssessments.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => x.PersonId == person.Id && x.Slug == slug)
            .Select(x => (Guid?)x.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new GrowthNotFoundException();
    }

    private async Task<HistoricalAssessmentDetail> ChangeAsync(
        HistoricalAssessment row,
        Action change,
        string action,
        string? reason,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        change();
        var snapshot = row.ToDetail();
        audit.Stage(
            "historical-assessment",
            row.Id,
            row.Version,
            action,
            new HistoricalAssessmentAuditSnapshot(snapshot, reason)
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return snapshot;
    }

    private sealed record HistoricalAssessmentAuditSnapshot(
        HistoricalAssessmentDetail Record,
        string? Reason
    );

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GrowthConflictException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new GrowthValidationException("growth.assessment.source-duplicate");
        }
    }
}
