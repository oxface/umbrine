using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Contracts;
using Umbrine.Handbook.Persistence;

namespace Umbrine.Handbook.Pages;

internal sealed class HandbookReader(HandbookDbContext db, IOrganizationAccess organizations)
    : IHandbookReader
{
    public async Task<IReadOnlyList<HandbookPageSummary>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        await organizations.GetAsync(cancellationToken);

        return await db
            .Pages.AsNoTracking()
            .Where(page => page.PublishedVersion != null)
            .OrderBy(page => page.Published!.Section)
            .ThenBy(page => page.Published!.Position)
            .ThenBy(page => page.Published!.Title)
            .ThenBy(page => page.Slug)
            .Select(page => new HandbookPageSummary(
                page.Slug,
                page.Published!.Title,
                page.Published.Section,
                page.Published.Position
            ))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<PublishedHandbookPage> GetAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        await organizations.GetAsync(cancellationToken);

        return await db
                .Pages.AsNoTracking()
                .Where(page => page.Slug == slug && page.PublishedVersion != null)
                .Select(page => new PublishedHandbookPage(
                    page.Slug,
                    page.Published!.Title,
                    page.Published.Section,
                    page.Published.Position,
                    page.Published.Markdown,
                    page.PublishedVersion!.Value
                ))
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new HandbookPageNotFoundException();
    }
}
