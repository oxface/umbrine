using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Directory;

internal sealed class PersonnelDirectory(
    PersonnelDbContext db,
    IOrganizationMemberDirectory members
) : IPersonnelDirectory, IImportedPersonnelProfiles, IPersonnelEmploymentDates
{
    public async Task<PersonnelDirectoryEntry?> FindByUserAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var member = await members.FindAsync(userId, cancellationToken);
        if (member is not { IsActive: true })
            return null;
        var person = await db
            .People.AsNoTracking()
            .Where(x => x.RecordedProfile != null && x.LinkedUserId == userId)
            .Select(x => new
            {
                x.Id,
                x.Slug,
                x.RecordedProfile!.DisplayName,
            })
            .SingleOrDefaultAsync(cancellationToken);
        return person is null
            ? null
            : new(person.Id, person.Slug, person.DisplayName, userId, true, member.ReadmissionId);
    }

    public async Task<IReadOnlyList<PersonnelDirectoryEntry>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        // The Access directory enforces active caller admission independently of consumer permissions.
        var active = (await members.ListActiveAsync(cancellationToken)).ToDictionary(member =>
            member.UserId
        );
        return (
            await db
                .People.AsNoTracking()
                .Where(x => x.RecordedProfile != null)
                .OrderBy(x => x.RecordedProfile!.DisplayName)
                .ThenBy(x => x.Id)
                .Select(x => new
                {
                    x.Id,
                    x.Slug,
                    RecordedName = x.RecordedProfile!.DisplayName,
                    x.LinkedUserId,
                })
                .ToArrayAsync(cancellationToken)
        )
            .Select(x =>
            {
                var member = x.LinkedUserId is { } userId ? active.GetValueOrDefault(userId) : null;
                return new PersonnelDirectoryEntry(
                    x.Id,
                    x.Slug,
                    x.RecordedName!,
                    x.LinkedUserId,
                    x.LinkedUserId is null || member is not null,
                    member?.ReadmissionId
                );
            })
            .ToArray();
    }

    public async Task<DateTimeOffset?> FindAccountLinkedAtAsync(
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var key = personId.ToString("D");
        var user = userId.ToString("D");
        return await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(entry =>
                entry.SubjectType == "person"
                && entry.SubjectKey == key
                && entry.Action == "person.account-linked"
                && entry.Details.GetProperty(nameof(PersonAccountLinkedV1.UserId)).GetString()
                    == user
            )
            .MaxAsync(entry => (DateTimeOffset?)entry.OccurredAt, cancellationToken);
    }

    public async Task<IReadOnlyList<ImportedPersonnelProfile>> ResolveAsync(
        string[] sourceKeys,
        CancellationToken cancellationToken
    ) =>
        await db
            .People.AsNoTracking()
            .Where(item =>
                item.RecordedProfile != null
                && item.ImportSourceKey != null
                && sourceKeys.Contains(item.ImportSourceKey)
            )
            .Select(item => new ImportedPersonnelProfile(
                item.ImportSourceKey!,
                item.Id,
                item.RecordedProfile!.DisplayName
            ))
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<PersonnelEmploymentDates>> ListAsync(
        Guid[] personIds,
        CancellationToken cancellationToken
    ) =>
        await db.Set<EmploymentPeriodRow>()
            .AsNoTracking()
            .Where(period => personIds.Contains(period.PersonId))
            .Select(period => new PersonnelEmploymentDates(
                period.PersonId,
                period.StartOn,
                period.EndOn
            ))
            .ToArrayAsync(cancellationToken);
}
