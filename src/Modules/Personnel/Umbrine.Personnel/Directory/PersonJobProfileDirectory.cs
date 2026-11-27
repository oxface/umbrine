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
        var current = await CurrentForPeopleAsync([personId], effectiveOn, cancellationToken);
        return current.GetValueOrDefault(personId) ?? [];
    }

    public async Task<
        IReadOnlyDictionary<Guid, IReadOnlyList<PersonJobProfileAssignment>>
    > CurrentForPeopleAsync(
        Guid[] personIds,
        DateOnly effectiveOn,
        CancellationToken cancellationToken
    )
    {
        await permissions.ListMineAsync(cancellationToken);
        var rows = await db
            .RoleAssignments.AsNoTracking()
            .Where(x =>
                personIds.Contains(x.PersonId)
                && x.StartsOn <= effectiveOn
                && (x.EndsOn == null || x.EndsOn >= effectiveOn)
                && db.People.Any(person =>
                    person.Id == x.PersonId && person.RecordedProfile != null
                )
            )
            .OrderBy(x => x.Position)
            .Select(x => new
            {
                x.PersonId,
                Assignment = new PersonJobProfileAssignment(
                    x.Id,
                    new(x.ProfileSlug, x.ProfileRevision, x.ProfileName),
                    x.JobTitle,
                    x.CareerLevel,
                    x.StartsOn,
                    x.EndsOn
                ),
            })
            .ToArrayAsync(cancellationToken);

        return rows.GroupBy(x => x.PersonId)
            .ToDictionary(
                group => group.Key,
                group =>
                    (IReadOnlyList<PersonJobProfileAssignment>)
                        group.Select(x => x.Assignment).ToArray()
            );
    }
}
