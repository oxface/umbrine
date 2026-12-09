using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Workflows;

namespace Umbrine.Hiring.Considerations;

internal static class ConsiderationQueries
{
    internal static IQueryable<Consideration> Visible(
        HiringDbContext db,
        Guid ownerId,
        bool viewAll
    ) => db.Considerations.Where(x => viewAll || x.OwnerId == ownerId);

    /// <summary>Selects the considerations the actor owns, views through view-all or coordinates in the Workflow.</summary>
    /// <remarks>Used only by the Workflow's internal application-review reads. Other Workflow participants are not admitted.</remarks>
    internal static IQueryable<Consideration> VisibleToCoordinator(
        HiringDbContext db,
        Guid actor,
        bool viewAll
    )
    {
        var coordinated = HiringPipelineAccess.CoordinatedConsiderationIds(
            db.Set<HiringPipelineCase>(),
            actor
        );
        return db.Considerations.Where(x =>
            viewAll || x.OwnerId == actor || coordinated.Contains(x.Id)
        );
    }

    internal static async Task<Consideration> GetRequiredAsync(
        HiringDbContext db,
        string slug,
        Guid ownerId,
        bool viewAll,
        CancellationToken cancellationToken
    ) => await GetRequiredAsync(db, Visible, slug, ownerId, viewAll, cancellationToken);

    /// <summary>Loads one consideration through the supplied visibility query, such as <see cref="VisibleToCoordinator"/>.</summary>
    internal static async Task<Consideration> GetRequiredAsync(
        HiringDbContext db,
        Func<HiringDbContext, Guid, bool, IQueryable<Consideration>> visible,
        string slug,
        Guid actor,
        bool viewAll,
        CancellationToken cancellationToken
    ) =>
        await visible(db, actor, viewAll)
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
        _ = await db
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
