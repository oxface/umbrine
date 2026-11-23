using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Directory;

internal sealed class PersonJobProfileDirectory(
    PersonnelDbContext db,
    IBusinessPermissions permissions
) : IPersonJobProfileDirectory
{
    public async Task<IReadOnlyList<PersonJobProfileAssignment>> CurrentAsync(
        Guid personId,
        DateOnly effectiveOn,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        return await db
            .RoleAssignments.AsNoTracking()
            .Where(x =>
                x.PersonId == personId
                && x.StartsOn <= effectiveOn
                && (x.EndsOn == null || x.EndsOn >= effectiveOn)
                && db.People.Any(person =>
                    person.Id == x.PersonId && person.RecordedProfile != null
                )
            )
            .OrderBy(x => x.Position)
            .Select(x => new PersonJobProfileAssignment(
                x.Id,
                new PersonJobProfileReference(x.ProfileSlug, x.ProfileRevision, x.ProfileName),
                x.JobTitle,
                x.CareerLevel,
                x.StartsOn,
                x.EndsOn
            ))
            .ToArrayAsync(cancellationToken);
    }
}
