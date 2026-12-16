using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel;

// Read-side composition retains the context's tenant filter; entry points enforce permissions.
internal static class PeopleQueries
{
    internal static IQueryable<PersonSummary> Summaries(PersonnelDbContext db) =>
        db
            .People.AsNoTracking()
            .OrderBy(x => x.RecordedProfile!.DisplayName ?? x.DraftProfile.DisplayName)
            .ThenBy(x => x.Id)
            .Select(x => new PersonSummary(
                x.Id,
                x.Slug,
                x.RecordedProfile!.DisplayName ?? x.DraftProfile.DisplayName,
                x.RecordedProfile == null ? "Draft" : "Registered",
                x.DraftProfile != x.RecordedProfile,
                x.Version
            ));

    internal static IQueryable<Guid> LinkedUserIds(PersonnelDbContext db) =>
        db
            .People.AsNoTracking()
            .Where(x => x.LinkedUserId != null)
            .Select(x => x.LinkedUserId!.Value);

    // Separation-of-duties guards treat every account that is or was linked to a record as its
    // subject. Each link commits an append-only history entry, so unlinking cannot clear it.
    internal static IQueryable<Guid> SubjectPersonIds(PersonnelDbContext db, Guid userId)
    {
        var user = userId.ToString("D");
        var linked = LinkHistory(db)
            .Where(entry =>
                entry.Details.GetProperty(nameof(PersonAccountLinkedV1.UserId)).GetString() == user
            )
            .Select(entry => entry.SubjectKey);
        return db
            .People.AsNoTracking()
            .Where(person => person.LinkedUserId == userId || linked.Contains(person.Id.ToString()))
            .Select(person => person.Id);
    }

    internal static async Task<IReadOnlySet<Guid>> SubjectAccountIdsAsync(
        PersonnelDbContext db,
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var key = personId.ToString("D");
        var linked = await LinkHistory(db)
            .Where(entry => entry.SubjectKey == key)
            .Select(entry =>
                entry.Details.GetProperty(nameof(PersonAccountLinkedV1.UserId)).GetString()
            )
            .ToArrayAsync(cancellationToken);
        var current = await db
            .People.AsNoTracking()
            .Where(person => person.Id == personId)
            .Select(person => person.LinkedUserId)
            .SingleOrDefaultAsync(cancellationToken);

        return linked
            .Select(userId => (Guid?)Guid.Parse(userId!))
            .Append(current)
            .OfType<Guid>()
            .ToHashSet();
    }

    internal static async Task<bool> IsSubjectAccountAsync(
        PersonnelDbContext db,
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    ) => (await SubjectAccountIdsAsync(db, personId, cancellationToken)).Contains(userId);

    private static IQueryable<AuditRecord> LinkHistory(PersonnelDbContext db) =>
        db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(entry =>
                entry.SubjectType == "person" && entry.Action == "person.account-linked"
            );
}
