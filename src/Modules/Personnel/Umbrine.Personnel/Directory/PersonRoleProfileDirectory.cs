using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Directory;

internal sealed class PersonRoleProfileDirectory(
    PersonnelDbContext db,
    IBusinessPermissions permissions
) : IPersonRoleProfileDirectory
{
    public async Task<IReadOnlyList<PersonRoleAssignment>> CurrentAsync(
        Guid personId,
        DateOnly effectiveOn,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        var data = await db
            .People.AsNoTracking()
            .Where(x => x.Id == personId && x.RecordedProfile != null)
            .Select(x => x.RoleAssignments)
            .SingleOrDefaultAsync(cancellationToken);
        return (data?.Deserialize<PersonRoleAssignment[]>() ?? [])
            .Where(x => x.StartsOn <= effectiveOn && (x.EndsOn == null || x.EndsOn >= effectiveOn))
            .ToArray();
    }
}
