using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.InterviewContent;

internal sealed class InterviewContentExclusions(
    HiringDbContext db,
    InterviewContentAuthorization authorization,
    CriterionAuthorization criterionAuthorization,
    InterviewContentSources sources,
    TimeProvider clock,
    InterviewContentLibraryLocks libraryLocks
) : IInterviewContentExclusions
{
    public async Task<PagedResult<InterviewContentExclusionEntry>> ListAsync(
        PageRequest page,
        string? criterionSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        var canViewCriteria = await criterionAuthorization.CanViewCriteriaAsync(cancellationToken);
        var query = db
            .InterviewContentExclusions.AsNoTracking()
            .Where(x => x.OwnerId == authorization.CurrentUserId);
        if (!string.IsNullOrWhiteSpace(criterionSlug))
            query = query.Where(x =>
                x.Criteria.Any(reference => reference.CriterionSlug == criterionSlug)
            );
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(
            rows.Select(x => x.ToEntry(canViewCriteria)).ToArray(),
            page.PageIndex,
            page.PageSize,
            count
        );
    }

    public async Task ExcludeAsync(
        string slug,
        ExcludeInterviewContent request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var item = await db.InterviewContent.SingleOrDefaultAsync(
            x => x.Slug == slug,
            cancellationToken
        ) ?? throw new InterviewContentNotFoundException();
        item.EnsureVersionMatches(request.ExpectedVersion);
        var revision = await db.InterviewContentRevisions.SingleAsync(
            x => x.ItemId == item.Id && x.Number == (item.DraftNumber ?? item.PublishedNumber),
            cancellationToken
        );

        // Snapshot only what the ordinary revision reader would return to this author.
        await sources.ResolveAsync(revision.ToDraft(), cancellationToken);
        if (
            !await db.InterviewContentExclusions.AnyAsync(
                x => x.OwnerId == authorization.CurrentUserId && x.ItemId == item.Id,
                cancellationToken
            )
        )
            db.InterviewContentExclusions.Add(
                InterviewContentExclusionRow.Create(
                    db.RequiredOrganization,
                    authorization.CurrentUserId,
                    item.Id,
                    revision.ToProposal(),
                    request.Reason,
                    clock.GetUtcNow()
                )
            );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task RestoreAsync(Guid exclusionId, CancellationToken cancellationToken)
    {
        await authorization.EnsureCanViewContentAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await libraryLocks.LockAsync(cancellationToken);
        var row = await db.InterviewContentExclusions.SingleOrDefaultAsync(
            x => x.Id == exclusionId && x.OwnerId == authorization.CurrentUserId,
            cancellationToken
        ) ?? throw new InterviewContentNotFoundException();
        db.InterviewContentExclusions.Remove(row);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
