using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Affiliations;

internal sealed class PersonnelLocationDirectory(PersonnelDbContext db)
    : IPersonnelLocationDirectory
{
    public async Task<IReadOnlyDictionary<Guid, PersonnelLocationTimeline>> ReadAsync(
        Guid[] personIds,
        CancellationToken cancellationToken
    )
    {
        var periods = await db
            .Affiliations.AsNoTracking()
            .Where(row =>
                personIds.Contains(row.PersonId)
                && row.Kind == PersonAffiliationKind.Location
                && row.CancelledAt == null
            )
            .Select(row => new
            {
                row.PersonId,
                Period = new PersonnelLocationPeriod(row.DefinitionId, row.StartsOn, row.EndsOn),
            })
            .ToArrayAsync(cancellationToken);

        return periods
            .GroupBy(row => row.PersonId)
            .ToDictionary(
                group => group.Key,
                group => new PersonnelLocationTimeline(group.Select(row => row.Period).ToArray())
            );
    }
}
