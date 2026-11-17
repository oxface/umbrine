using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Directory;

internal sealed class PersonnelResponsibilities(
    PersonnelDbContext db,
    IOrganizationMemberDirectory members
) : IPersonnelResponsibilities
{
    public async Task<IReadOnlyList<Guid>> ListResponsiblePersonIdsAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        if (await members.FindAsync(userId, cancellationToken) is not { IsActive: true })
            return [];
        return await db
            .People.AsNoTracking()
            .Where(x => x.RecordedProfile != null && x.ResponsibleHrUserIds.Contains(userId))
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<bool> IsResponsibleHrAsync(
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        if (await members.FindAsync(userId, cancellationToken) is not { IsActive: true })
            return false;
        return await db
            .People.AsNoTracking()
            .AnyAsync(
                x =>
                    x.Id == personId
                    && x.RecordedProfile != null
                    && x.ResponsibleHrUserIds.Contains(userId),
                cancellationToken
            );
    }
}
