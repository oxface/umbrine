using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Directory;

internal sealed class UnitLeadDirectory(
    IPersonnelDirectory people,
    PersonnelDbContext db,
    IOrganizationMemberDirectory members
) : IUnitLeadDirectory
{
    public async Task<IReadOnlyList<UnitLeadCandidate>> ListEligibleAsync(
        CancellationToken cancellationToken
    ) =>
        (await people.ListAsync(cancellationToken))
            .Where(person => person.IsAvailable)
            .Select(person => new UnitLeadCandidate(person.Id, person.DisplayName, person.Slug))
            .ToArray();

    public async Task<UnitLeadCandidate?> FindEligibleAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var person = await db
            .People.AsNoTracking()
            .Where(row => row.Id == personId && row.RecordedProfile != null)
            .Select(row => new
            {
                row.Id,
                row.RecordedProfile!.DisplayName,
                row.Slug,
                row.LinkedUserId,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (person is null)
            return null;

        if (
            person.LinkedUserId is { } userId
            && await members.FindAsync(userId, cancellationToken) is not { IsActive: true }
        )
            return null;

        return new(person.Id, person.DisplayName, person.Slug);
    }
}
