using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Persistence;

namespace Umbrine.Access.Availability;

internal static class OrganizationAvailabilityQueries
{
    // Keeping this read projection out of the Access registry model preserves independent migrations.
    internal static IQueryable<Guid> SuspendedOrganizations(this AccessDbContext db) =>
        db.Database.SqlQueryRaw<Guid>(
            """
            SELECT "OrganizationId" AS "Value"
            FROM access.organization_availability
            WHERE NOT "IsActive"
            """
        );
}
