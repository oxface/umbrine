using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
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

    public async Task<IReadOnlyList<PersonnelDirectoryEntry>> ListByIdAsync(
        IReadOnlyCollection<Guid> personIds,
        CancellationToken cancellationToken
    )
    {
        var ids = personIds.Distinct().ToArray();
        DirectoryRow[] people = [];
        if (ids.Length > 0)
            people = await db
                .People.AsNoTracking()
                .Where(x => x.RecordedProfile != null && ids.Contains(x.Id))
                .OrderBy(x => x.RecordedProfile!.DisplayName)
                .ThenBy(x => x.Id)
                .Select(x => new DirectoryRow(
                    x.Id,
                    x.Slug,
                    x.RecordedProfile!.DisplayName,
                    x.LinkedUserId
                ))
                .ToArrayAsync(cancellationToken);

        // Always consult Access so the caller's active admission is enforced, as ListAsync does.
        return await ToEntriesAsync(people, cancellationToken);
    }

    public async Task<PagedResult<PersonnelDirectoryEntry>> ListAvailableAsync(
        string? search,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;

        // Linking requires an active membership and Access retains memberships after suspension,
        // so a linked person is unavailable exactly when their account is listed as inactive.
        var inactive = (await members.ListInactiveUserIdsAsync(cancellationToken)).ToArray();
        var query = db
            .People.AsNoTracking()
            .Where(x =>
                x.RecordedProfile != null
                && (x.LinkedUserId == null || !inactive.Contains(x.LinkedUserId.Value))
            );
        if (search?.Trim() is { Length: > 0 } term)
        {
            var pattern =
                "%"
                + term.Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal)
                + "%";
            query = query.Where(x =>
                EF.Functions.ILike(x.RecordedProfile!.DisplayName, pattern, "\\")
            );
        }

        var count = await query.CountAsync(cancellationToken);
        var people = await query
            .OrderBy(x => x.RecordedProfile!.DisplayName)
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(x => new DirectoryRow(
                x.Id,
                x.Slug,
                x.RecordedProfile!.DisplayName,
                x.LinkedUserId
            ))
            .ToArrayAsync(cancellationToken);
        return new(
            await ToEntriesAsync(people, cancellationToken),
            page.PageIndex,
            page.PageSize,
            count
        );
    }

    // Resolves current availability from the memberships of the rows' linked accounts only.
    private async Task<PersonnelDirectoryEntry[]> ToEntriesAsync(
        IReadOnlyList<DirectoryRow> people,
        CancellationToken cancellationToken
    )
    {
        var linked = people.Select(x => x.LinkedUserId).OfType<Guid>().ToArray();
        var active = (await members.ListByUserIdAsync(linked, cancellationToken))
            .Where(member => member.IsActive)
            .ToDictionary(member => member.UserId);
        return people
            .Select(x =>
            {
                var member = x.LinkedUserId is { } userId ? active.GetValueOrDefault(userId) : null;
                return new PersonnelDirectoryEntry(
                    x.Id,
                    x.Slug,
                    x.DisplayName,
                    x.LinkedUserId,
                    x.LinkedUserId is null || member is not null,
                    member?.ReadmissionId
                );
            })
            .ToArray();
    }

    private sealed record DirectoryRow(
        Guid Id,
        string Slug,
        string DisplayName,
        Guid? LinkedUserId
    );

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
        var recentLinks = links
            .GroupBy(row => row.SubjectKey)
            .Select(person =>
            {
                var history = person.OrderByDescending(row => row.Version).ToArray();
                var userId = history[0].UserId;
                return (
                    PersonId: Guid.Parse(person.Key!),
                    UserId: Guid.Parse(userId!),
                    History: history.TakeWhile(row => row.UserId == userId).ToArray()
                );
            })
            .ToArray();
        var suspensions = await members.ListSuspensionsAsync(
            recentLinks.Select(row => row.UserId).Distinct().ToArray(),
            notBefore,
            cancellationToken
        );
        return recentLinks
            .SelectMany(person =>
            {
                var latest = person.History[0];
                var losses = suspensions[person.UserId]
                    .Select(at =>
                    {
                        // Relinking after a suspension cannot restore a designation from the old
                        // admission. If suspension fell in a link gap, the earlier unlink began the block.
                        var link = person.History.FirstOrDefault(row => row.OccurredAt <= at);
                        return link?.Action switch
                        {
                            "person.account-linked" => at,
                            "person.account-unlinked" => link.OccurredAt,
                            _ => (DateTimeOffset?)null,
                        };
                    });
                return losses
                    .Append(latest.Action == "person.account-unlinked" ? latest.OccurredAt : null)
                    .OfType<DateTimeOffset>()
                    .Where(at => at >= notBefore)
                    .Select(at => (person.PersonId, At: at));
            })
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
