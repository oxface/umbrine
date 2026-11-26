using System.Data;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People
{
    public async Task<UnitManagementWorkspace> GetUnitManagementAsync(
        Guid unitId,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        var structure = await organizationStructure.GetAsync(cancellationToken);
        if (
            !structure.Definitions.Any(unit =>
                unit.Id == unitId && unit.Kind != StructureDefinitionKind.Location
            )
        )
            throw new PersonNotFoundException();

        var today = structure.Today;
        await using var snapshot = await db.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead,
            cancellationToken
        );
        var affiliatedIds = db
            .Affiliations.Where(affiliation =>
                affiliation.DefinitionId == unitId
                && affiliation.Kind == PersonAffiliationKind.Unit
                && affiliation.CancelledAt == null
                && affiliation.StartsOn <= today
                && (affiliation.EndsOn == null || affiliation.EndsOn >= today)
            )
            .Select(x => x.PersonId);
        var unitPeople = await ReportingPeople(
                RecordedPeopleForReporting()
                    .Where(person => affiliatedIds.Contains(person.Id))
                    .OrderBy(person => person.RecordedProfile!.DisplayName)
                    .ThenBy(person => person.Id)
            )
            .ToArrayAsync(cancellationToken);
        var managers = await (
            from line in db.ReportingLines.AsNoTracking()
            join manager in RecordedPeopleForReporting() on line.ManagerId equals manager.Id
            where
                affiliatedIds.Contains(line.PersonId)
                && line.CancelledAt == null
                && line.StartsOn <= today
                && (line.EndsOn == null || line.EndsOn >= today)
            select new
            {
                line.PersonId,
                Manager = new ReportingPerson(
                    manager.Id,
                    manager.Slug,
                    manager.RecordedProfile!.DisplayName
                ),
            }
        ).ToDictionaryAsync(x => x.PersonId, x => x.Manager, cancellationToken);
        await snapshot.CommitAsync(cancellationToken);

        return new(
            today,
            unitPeople
                .Select(person => new UnitManagementEntry(
                    person,
                    managers.GetValueOrDefault(person.Id)
                ))
                .ToArray()
        );
    }
}
