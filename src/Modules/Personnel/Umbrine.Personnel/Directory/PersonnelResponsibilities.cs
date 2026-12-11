using Gloaming.Auditing.EntityFrameworkCore;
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
        var ownRecords = PeopleQueries.SubjectPersonIds(db, userId);
        return await db
            .People.AsNoTracking()
            .Where(x =>
                x.RecordedProfile != null
                && x.ResponsibleHrUserIds.Contains(userId)
                && !ownRecords.Contains(x.Id)
            )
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
        var ownRecords = PeopleQueries.SubjectPersonIds(db, userId);
        return await db
            .People.AsNoTracking()
            .AnyAsync(
                x =>
                    x.Id == personId
                    && x.RecordedProfile != null
                    && x.ResponsibleHrUserIds.Contains(userId)
                    && !ownRecords.Contains(x.Id),
                cancellationToken
            );
    }

    public async Task<IReadOnlyDictionary<Guid, DateTimeOffset>> ListResponsibilityAssignedAtAsync(
        Guid userId,
        IReadOnlyCollection<Guid> personIds,
        CancellationToken cancellationToken
    )
    {
        if (personIds.Count == 0)
            return new Dictionary<Guid, DateTimeOffset>();

        var keys = personIds.Select(id => id.ToString("D")).ToArray();
        var user = userId.ToString("D");
        var assignments = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(entry =>
                entry.SubjectType == "person"
                && entry.Action == "person.responsible-hr-changed"
                && keys.Contains(entry.SubjectKey)
                && entry
                    .Details.GetProperty(nameof(PersonResponsibleHrChangedV1.UserId))
                    .GetString() == user
                && entry
                    .Details.GetProperty(nameof(PersonResponsibleHrChangedV1.IsAssigned))
                    .GetBoolean()
            )
            .Select(entry => new { entry.SubjectKey, entry.OccurredAt })
            .ToArrayAsync(cancellationToken);

        return assignments
            .GroupBy(entry => Guid.Parse(entry.SubjectKey!))
            .ToDictionary(group => group.Key, group => group.Max(entry => entry.OccurredAt));
    }
}
