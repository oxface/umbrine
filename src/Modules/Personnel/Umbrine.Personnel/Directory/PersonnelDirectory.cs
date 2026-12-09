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

    public async Task<ILookup<Guid, DateTimeOffset>> ListAccountAvailabilityLossesAsync(
        Guid[] personIds,
        DateTimeOffset notBefore,
        CancellationToken cancellationToken
    )
    {
        var keys = personIds.Select(id => id.ToString("D")).ToArray();
        var links = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(row =>
                row.SubjectType == "person"
                && keys.Contains(row.SubjectKey)
                && (
                    row.Action == "person.account-linked" || row.Action == "person.account-unlinked"
                )
            )
            .Select(row => new
            {
                row.SubjectKey,
                row.Action,
                row.OccurredAt,
                Version = row.Details.GetProperty(nameof(PersonAccountLinkedV1.Version)).GetInt64(),
                UserId = row.Details.GetProperty(nameof(PersonAccountLinkedV1.UserId)).GetString(),
            })
            .ToArrayAsync(cancellationToken);
        var currentLinks = links
            .GroupBy(row => row.SubjectKey)
            .Select(person =>
                (
                    PersonId: Guid.Parse(person.Key!),
                    Latest: person.MaxBy(row => row.Version)!,
                    LinkedAt: person
                        .Where(row => row.Action == "person.account-linked")
                        .MaxBy(row => row.Version)
                        ?.OccurredAt
                )
            )
            .ToArray();
        var suspensions = await members.ListSuspensionsAsync(
            currentLinks.Select(row => Guid.Parse(row.Latest.UserId!)).Distinct().ToArray(),
            notBefore,
            cancellationToken
        );
        return currentLinks
            .SelectMany(person =>
                suspensions[Guid.Parse(person.Latest.UserId!)]
                    .Where(at =>
                        at >= person.LinkedAt
                        && (
                            person.Latest.Action == "person.account-linked"
                            || at <= person.Latest.OccurredAt
                        )
                    )
                    .Concat(
                        person.Latest.Action == "person.account-unlinked"
                        && person.Latest.OccurredAt >= notBefore
                            ? [person.Latest.OccurredAt]
                            : []
                    )
                    .Select(at => (person.PersonId, At: at))
            )
            .ToLookup(row => row.PersonId, row => row.At);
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
