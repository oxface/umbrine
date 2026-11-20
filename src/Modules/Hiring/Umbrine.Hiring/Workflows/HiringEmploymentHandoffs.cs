using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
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
    public async Task<HireEmploymentHandoff?> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    )
    {
        var source = await FindAsync(considerationSlug, cancellationToken);
        if (source is null)
            return null;

        var existing = await employment.FindAsync(source.Id, cancellationToken);
        return source.IsWithdrawn && existing is null ? null : source.ToContract(existing);
    }

    public async Task<HireEmploymentHandoff> ApplyAsync(
        string considerationSlug,
        ApplyHireEmploymentHandoff request,
        CancellationToken cancellationToken
    )
    {
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.Manage, cancellationToken))
            throw new AccessDeniedException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await ConsiderationQueries.LockContextAsync(db, considerationSlug, cancellationToken);
        var source =
            await FindAsync(considerationSlug, cancellationToken)
            ?? throw new ConsiderationNotFoundException();
        if (source.Version != request.ExpectedVersion || source.IsWithdrawn)
            throw new HiringConflictException();

        var existing = await employment.FindAsync(source.Id, cancellationToken);
        if (existing is null)
        {
            var pipeline = await db.Set<HiringPipelineCase>()
                .AsNoTracking()
                .AsSplitQuery()
                .SingleAsync(row => row.ConsiderationId == source.Id, cancellationToken);
            if (await corrections.FindAsync(pipeline, cancellationToken) is not null)
                throw new HiringConflictException();
        }

        var period = await employment.RecordAsync(
            new(source.Id, new(source.Name, source.Email), source.StartOn),
            request.ExistingPersonSlug,
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return source.ToContract(period);
    }

    private async Task<ConfirmedSource?> FindAsync(string slug, CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(PersonnelPermissions.Manage, cancellationToken))
            throw new AccessDeniedException();

        return await (
            from consideration in db.Considerations.AsNoTracking().IgnoreAutoIncludes()
            join row in db.Set<HiringPipelineCase>().AsNoTracking().IgnoreAutoIncludes()
                on consideration.Id equals row.ConsiderationId
            join opening in db.Openings.AsNoTracking().IgnoreAutoIncludes()
                on consideration.OpeningId equals opening.Id
            where
                consideration.Slug == slug
                && !consideration.IsArchived
                && (
                    row.State == HiringPipelineState.Hired
                    || row.State == HiringPipelineState.Withdrawn
                )
                && row.StartDate != null
            select new ConfirmedSource(
                row.ConsiderationId,
                row.Version,
                row.HiredName,
                row.HiredEmail,
                opening.Slug,
                row.StartDate!.Value,
                row.State == HiringPipelineState.Withdrawn
            )
        ).SingleOrDefaultAsync(cancellationToken);
    }

    private sealed record ConfirmedSource(
        Guid Id,
        long Version,
        string Name,
        string? Email,
        string OpeningSlug,
        DateOnly StartOn,
        bool IsWithdrawn
    )
    {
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
            );
    }
}
