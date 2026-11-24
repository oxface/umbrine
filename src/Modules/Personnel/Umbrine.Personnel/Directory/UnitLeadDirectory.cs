using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Directory;

internal sealed class UnitLeadDirectory(IPersonnelDirectory people) : IUnitLeadDirectory
{
    public async Task<IReadOnlyList<UnitLeadCandidate>> ListEligibleAsync(
        CancellationToken cancellationToken
    ) =>
        (await people.ListAsync(cancellationToken))
            .Where(person => person.IsAvailable)
            .Select(person => new UnitLeadCandidate(person.Id, person.DisplayName, person.Slug))
            .ToArray();
}
