using System.Data;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Hiring.Workflows;

internal sealed class HiringEmploymentHandoffs(
    HiringDbContext db,
    IBusinessPermissions permissions,
    IConfirmedHireEmployment employment,
    WorkflowCorrections corrections
) : IHiringEmploymentHandoffs
{
    public async Task<PagedResult<HireEmploymentIntakeItem>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        var offset = page.Offset;

        // Eligibility, count and page read one Hiring snapshot, so a concurrent withdrawal cannot
        // list a source that the count or the recorded-withdrawal lookup did not see.
        // Personnel's recorded lookup runs outside this snapshot and stays consistent with it:
        // recorded sources are never removed, and recording requires a non-withdrawn source under
        // the consideration lock, so a source withdrawn here was either recorded before that
        // withdrawal committed or can never be recorded.
        await using var snapshot = await db.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead,
            cancellationToken
        );
        var candidates = Sources();
        var withdrawnIds = await candidates
            .Where(source => source.IsWithdrawn)
            .Select(source => source.Id)
            .ToArrayAsync(cancellationToken);
        var recordedWithdrawals = await employment.FindRecordedSourceIdsAsync(
            withdrawnIds,
            cancellationToken
        );
        var current = candidates.Where(source =>
            !source.IsWithdrawn || recordedWithdrawals.Contains(source.Id)
        );
        var count = await current.CountAsync(cancellationToken);
        var sources = await current
            .OrderByDescending(source => source.StartOn)
            .ThenBy(source => source.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        var recorded = (
            await employment.FindRecordedSourceIdsAsync(
                sources.Where(source => !source.IsWithdrawn).Select(source => source.Id).ToArray(),
                cancellationToken
            )
        ).ToHashSet();
        await snapshot.CommitAsync(cancellationToken);

        return new(
            sources
                .Select(source => new HireEmploymentIntakeItem(
                    source.ConsiderationSlug,
                    source.Name,
                    source.OpeningName,
                    source.StartOn,
                    source.IsWithdrawn || recorded.Contains(source.Id),
                    source.IsWithdrawn
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }

    public async Task<HireEmploymentHandoff?> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);
        var source = await FindAsync(considerationSlug, cancellationToken);
        if (source is null)
            return null;

        var existing = await employment.FindAsync(source.Id, cancellationToken);
        if (source.IsWithdrawn && existing is null)
            return null;

        return source.ToContract(existing) with
        {
            SourceCorrectionPending =
                existing is null && await HasPendingCorrectionAsync(source.Id, cancellationToken),
        };
    }

    public async Task<HireEmploymentHandoff> ApplyAsync(
        string considerationSlug,
        ApplyHireEmploymentHandoff request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManagePeopleAsync(cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ConsiderationQueries.LockContextAsync(db, considerationSlug, cancellationToken);
        var source = await FindAsync(considerationSlug, cancellationToken)
            ?? throw new ConsiderationNotFoundException();
        if (source.Version != request.ExpectedVersion || source.IsWithdrawn)
            throw new HiringConflictException();

        var existing = await employment.FindAsync(source.Id, cancellationToken);
        if (existing is null && await HasPendingCorrectionAsync(source.Id, cancellationToken))
            throw new HiringConflictException();

        var period = await employment.RecordAsync(
            new(source.Id, new(source.Name, source.Email), source.StartOn),
            request.ExistingPersonSlug,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return source.ToContract(period);
    }

    private async Task EnsureCanManagePeopleAsync(CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.Manage, cancellationToken))
            throw new AccessDeniedException();
    }

    private Task<ConfirmedSource?> FindAsync(string slug, CancellationToken cancellationToken) =>
        Sources()
            .SingleOrDefaultAsync(source => source.ConsiderationSlug == slug, cancellationToken);

    private async Task<bool> HasPendingCorrectionAsync(Guid id, CancellationToken cancellationToken)
    {
        var pipeline = await db.Set<HiringPipelineCase>()
            .AsNoTracking()
            .AsSplitQuery()
            .SingleAsync(row => row.ConsiderationId == id, cancellationToken);
        return await corrections.FindAsync(pipeline, cancellationToken) is not null;
    }

    // Archiving hides a confirmed hire but not a withdrawal: a recorded withdrawal stays visible
    // to Personnel, and callers return a withdrawal only when its employment was recorded.
    private IQueryable<ConfirmedSource> Sources() =>
        from consideration in db.Considerations.AsNoTracking().IgnoreAutoIncludes()
        join row in db.Set<HiringPipelineCase>().AsNoTracking().IgnoreAutoIncludes()
            on consideration.Id equals row.ConsiderationId
        join opening in db.Openings.AsNoTracking().IgnoreAutoIncludes()
            on consideration.OpeningId equals opening.Id
        where
            (!consideration.IsArchived || row.State == HiringPipelineState.Withdrawn)
            && (
                row.State == HiringPipelineState.Hired || row.State == HiringPipelineState.Withdrawn
            )
            && row.StartDate != null
        select new ConfirmedSource
        {
            Id = row.ConsiderationId,
            Version = row.Version,
            Name = row.HiredName,
            Email = row.HiredEmail,
            OpeningSlug = opening.Slug,
            OpeningName = opening.Name,
            ConsiderationSlug = consideration.Slug,
            StartOn = row.StartDate!.Value,
            IsWithdrawn = row.State == HiringPipelineState.Withdrawn,
        };

    private sealed class ConfirmedSource
    {
        public Guid Id { get; init; }
        public long Version { get; init; }
        public required string Name { get; init; }
        public string? Email { get; init; }
        public required string OpeningSlug { get; init; }
        public required string OpeningName { get; init; }
        public required string ConsiderationSlug { get; init; }
        public DateOnly StartOn { get; init; }
        public bool IsWithdrawn { get; init; }

        internal HireEmploymentHandoff ToContract(EmploymentPeriod? period) =>
            new(
                Version,
                Name,
                Email,
                OpeningSlug,
                StartOn,
                period?.Id,
                period?.PersonSlug,
                IsWithdrawn
            )
            {
                OpeningName = OpeningName,
            };
    }
}
