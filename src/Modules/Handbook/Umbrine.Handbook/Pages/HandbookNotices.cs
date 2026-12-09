using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Persistence;

namespace Umbrine.Handbook.Pages;

[WorkflowNoticeKinds(typeof(HandbookNoticeKinds))]
internal sealed class HandbookNotices(
    HandbookDbContext db,
    IOrganizationAccess organizations,
    TimeProvider clock
) : IWorkflowNoticeSource
{
    public async Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        await organizations.GetAsync(cancellationToken);
        var since = clock.GetUtcNow().AddDays(-45);
        var pages = await db
            .Pages.AsNoTracking()
            .Where(page => page.PublishedVersion != null && page.PublishedAt >= since)
            .Select(page => new
            {
                page.Id,
                page.Slug,
                page.Published!.Title,
                page.PublishedVersion,
                page.PublishedAt,
            })
            .ToArrayAsync(cancellationToken);

        return pages
            .Select(page => new WorkflowNotice(
                new(HandbookNoticeKinds.Published, page.Id, page.PublishedVersion!.Value),
                page.PublishedAt!.Value,
                WorkflowNoticePortal.Employee,
                $"/handbook/pages/{page.Slug}",
                page.Title
            ))
            .ToArray();
    }
}
