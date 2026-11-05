using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Considerations;

internal static class ConsiderationQueries
{
    internal static IQueryable<Consideration> Visible(
        HiringDbContext db,
        Guid ownerId,
        bool viewAll
    ) => db.Considerations.Where(x => viewAll || x.OwnerId == ownerId);

    internal static async Task<Consideration> GetRequiredAsync(
        HiringDbContext db,
        string slug,
        Guid ownerId,
        bool viewAll,
        CancellationToken cancellationToken
    ) =>
        await Visible(db, ownerId, viewAll)
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken)
        ?? throw new ConsiderationNotFoundException();

    /// <summary>Locks the consideration and shared candidate profile for source-stable writes in the caller's transaction.</summary>
    internal static async Task LockContextAsync(
        HiringDbContext db,
        string slug,
        CancellationToken cancellationToken
    )
    {
        _ =
            await db
                .Database.SqlQuery<Guid?>(
                    $"""SELECT "Id" AS "Value" FROM hiring.considerations WHERE "OrganizationId" = {db.RequiredOrganization} AND "Slug" = {slug} FOR UPDATE"""
                )
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new ConsiderationNotFoundException();
        await db
            .Database.SqlQuery<Guid>(
                $"""SELECT c."Id" AS "Value" FROM hiring.candidates c WHERE c."OrganizationId" = {db.RequiredOrganization} AND c."Id" = (SELECT "CandidateId" FROM hiring.considerations WHERE "OrganizationId" = {db.RequiredOrganization} AND "Slug" = {slug}) FOR UPDATE"""
            )
            .SingleAsync(cancellationToken);
    }
}
