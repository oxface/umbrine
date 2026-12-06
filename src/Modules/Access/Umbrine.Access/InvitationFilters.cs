using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal static class InvitationFilters
{
    // Expired invitations remain unresolved until revoked, including for duplicate-email checks.
    internal static IQueryable<InvitationRow> Unresolved(this IQueryable<InvitationRow> query) =>
        query.Where(x => x.AcceptedBy == null && !x.IsRevoked);

    // Time is supplied by the caller so the entire predicate remains SQL-translatable.
    internal static IQueryable<InvitationRow> PendingAt(
        this IQueryable<InvitationRow> query,
        DateTimeOffset now
    ) => query.Unresolved().Where(x => x.ExpiresAt > now);

    /// <summary>
    /// Filters out superseded invitations. Executing the query requires the worker's function grant.
    /// </summary>
    internal static IQueryable<InvitationRow> NotSupersededByReadmission(
        this IQueryable<InvitationRow> query
    ) =>
        query.Where(x =>
            !AccessDbContext.InvitationSupersededByReadmission(x.OrganizationId, x.Id)
        );
}
