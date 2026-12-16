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

    public async Task<IReadOnlyList<Guid>> ListSubjectPersonIdsAsync(
        Guid userId,
        CancellationToken cancellationToken
    ) => await PeopleQueries.SubjectPersonIds(db, userId).ToArrayAsync(cancellationToken);

    public async Task<
        IReadOnlyDictionary<PersonnelAccountBinding, DateTimeOffset>
    > ListAccountAvailabilityLossesAsync(
        IReadOnlyCollection<PersonnelAccountBinding> bindings,
        CancellationToken cancellationToken
    )
    {
        if (bindings.Count == 0)
            return new Dictionary<PersonnelAccountBinding, DateTimeOffset>();

        var keys = bindings.Select(binding => binding.PersonId.ToString("D")).Distinct().ToArray();
        var links = (
            await db.Set<AuditRecord>()
                .AsNoTracking()
                .Where(row =>
                    row.SubjectType == "person"
                    && keys.Contains(row.SubjectKey)
                    && (
                        row.Action == "person.account-linked"
                        || row.Action == "person.account-unlinked"
                    )
                )
                .Select(row => new
                {
                    row.SubjectKey,
                    row.Action,
                    row.OccurredAt,
                    Version = row
                        .Details.GetProperty(nameof(PersonAccountLinkedV1.Version))
                        .GetInt64(),
                    UserId = row
                        .Details.GetProperty(nameof(PersonAccountLinkedV1.UserId))
                        .GetString(),
                })
                .ToArrayAsync(cancellationToken)
        )
            .Select(row => new AccountLinkChange(
                Guid.Parse(row.SubjectKey!),
                row.Action == "person.account-linked",
                row.OccurredAt,
                row.Version,
                Guid.Parse(row.UserId!)
            ))
            .OrderBy(row => row.Version)
            .ToLookup(row => row.PersonId);
        var bound = bindings
            .Distinct()
            .Select(binding =>
            {
                // The consumer confirmed the admission of the account linked at binding time.
                var confirmed = links[binding.PersonId]
                    .LastOrDefault(row => row.OccurredAt <= binding.BoundAt);
                return (
                    Binding: binding,
                    UserId: confirmed is { IsLink: true } ? confirmed.UserId : (Guid?)null
                );
            })
            .ToArray();
        var suspensions = await members.ListSuspensionsAsync(
            bound.Select(item => item.UserId).OfType<Guid>().Distinct().ToArray(),
            bound.Min(item => item.Binding.BoundAt),
            cancellationToken
        );

        var losses = new Dictionary<PersonnelAccountBinding, DateTimeOffset>();
        foreach (var (binding, userId) in bound)
        {
            var loss = userId is { } account
                ? FindLoss(binding, links[binding.PersonId], account, suspensions[account])
                : binding.BoundAt;
            if (loss is { } at)
                losses.Add(binding, at);
        }

        return losses;
    }

    // Readmission issues a new admission, so the first effective suspension after binding ends
    // the bound admission for good. Before that, the binding is available exactly while the bound
    // account is linked; the end of its last available interval starts the current loss.
    private static DateTimeOffset? FindLoss(
        PersonnelAccountBinding binding,
        IEnumerable<AccountLinkChange> history,
        Guid account,
        IEnumerable<DateTimeOffset> suspensions
    )
    {
        var suspendedAt = suspensions
            .Where(at => at >= binding.BoundAt)
            .Select(at => (DateTimeOffset?)at)
            .Min();
        var intervals = new List<(DateTimeOffset From, DateTimeOffset? Until)>();
        DateTimeOffset? linkedAt = null;
        foreach (var change in history.Where(change => change.UserId == account))
        {
            if (change.IsLink)
                linkedAt = change.OccurredAt;
            else if (linkedAt is { } from)
            {
                intervals.Add((from, change.OccurredAt));
                linkedAt = null;
            }
        }

        if (linkedAt is { } open)
            intervals.Add((open, null));

        DateTimeOffset? loss = binding.BoundAt;
        foreach (var (from, until) in intervals)
        {
            var start = from > binding.BoundAt ? from : binding.BoundAt;
            var end =
                until is { } unlinked && (suspendedAt is null || unlinked < suspendedAt)
                    ? unlinked
                    : suspendedAt;
            if (end is null)
                return null;
            if (start < end)
                loss = end;
        }

        return loss;
    }

    private sealed record AccountLinkChange(
        Guid PersonId,
        bool IsLink,
        DateTimeOffset OccurredAt,
        long Version,
        Guid UserId
    );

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
