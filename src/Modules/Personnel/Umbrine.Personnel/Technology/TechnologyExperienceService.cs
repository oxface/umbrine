using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Technology;

internal sealed class TechnologyExperienceService(
    PersonnelDbContext db,
    IPersonnelDirectory people,
    IActorContextAccessor actors,
    TimeProvider clock
) : IMyTechnologyExperience, ITechnologyExperienceDirectory
{
    private IQueryable<TechnologyExperienceEntry> Active =>
        db.TechnologyExperience.Where(entry => !entry.IsRemoved);

    public async Task<IReadOnlyList<TechnologyExperience>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        var personId = await RequirePersonAsync(cancellationToken);
        var entries = await Active
            .AsNoTracking()
            .Where(entry => entry.PersonId == personId)
            .OrderByDescending(entry => entry.LastUsedOn)
            .ThenBy(entry => entry.Id)
            .ToArrayAsync(cancellationToken);
        return entries.Select(entry => entry.Detail()).ToArray();
    }

    public async Task<TechnologyExperience> CreateAsync(
        SaveTechnologyExperience request,
        CancellationToken cancellationToken
    )
    {
        var personId = await RequirePersonAsync(cancellationToken);
        var entry = TechnologyExperienceEntry.Create(
            db.RequiredOrganization,
            personId,
            request,
            DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)
        );
        db.TechnologyExperience.Add(entry);
        await SaveAsync(entry, "technology-experience.recorded", cancellationToken);
        return entry.Detail();
    }

    public async Task<TechnologyExperience> UpdateAsync(
        Guid id,
        SaveTechnologyExperience request,
        CancellationToken cancellationToken
    )
    {
        var entry = await GetOwnedAsync(id, cancellationToken);
        entry.Update(request, DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime));
        await SaveAsync(entry, "technology-experience.updated", cancellationToken);
        return entry.Detail();
    }

    public async Task RemoveAsync(
        Guid id,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        var entry = await GetOwnedAsync(id, cancellationToken);
        entry.Remove(expectedVersion);
        await SaveAsync(entry, "technology-experience.removed", cancellationToken);
    }

    public async Task<IReadOnlyList<PersonTechnologyExperience>> FindAsync(
        Guid[] personIds,
        string[] technologyKeys,
        CancellationToken cancellationToken
    )
    {
        var entries = await Active
            .AsNoTracking()
            .Where(entry =>
                personIds.Contains(entry.PersonId)
                && entry.TechnologyKeys.Intersect(technologyKeys).Any()
            )
            .ToArrayAsync(cancellationToken);
        return entries
            .Select(entry => new PersonTechnologyExperience(entry.PersonId, entry.Detail()))
            .ToArray();
    }

    public async Task<IReadOnlyList<string>> ListLabelsAsync(
        Guid[] personIds,
        CancellationToken cancellationToken
    )
    {
        var labels = await Active
            .AsNoTracking()
            .Where(entry => personIds.Contains(entry.PersonId))
            .Select(entry => entry.Technologies)
            .ToArrayAsync(cancellationToken);
        return labels.SelectMany(group => group).Distinct(StringComparer.Ordinal).ToArray();
    }

    private async Task<TechnologyExperienceEntry> GetOwnedAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var personId = await RequirePersonAsync(cancellationToken);
        return await Active.SingleOrDefaultAsync(
                entry => entry.PersonId == personId && entry.Id == id,
                cancellationToken
            ) ?? throw new PersonNotFoundException();
    }

    private async Task<Guid> RequirePersonAsync(CancellationToken cancellationToken)
    {
        if (
            actors.Current.RequireIdentifiedActor() is not { Kind: ActorKind.Human } actor
            || !Guid.TryParseExact(actor.Id!.Value, "D", out var userId)
        )
            throw new AccessDeniedException();

        var person = await people.FindByUserAsync(userId, cancellationToken);
        return person?.Id
            ?? throw new PersonnelValidationException("personnel.technology.profile-required");
    }

    private async Task SaveAsync(
        TechnologyExperienceEntry entry,
        string action,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = clock.GetUtcNow();
        new EfAudit<PersonnelDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "personnel",
                action,
                "technology-experience",
                entry.Id.ToString("D"),
                "accepted",
                TechnologyExperienceChangedV2.SchemaVersion,
                JsonSerializer.SerializeToElement(
                    new TechnologyExperienceChangedV2(
                        entry.PersonId,
                        entry.Version,
                        entry.Detail(),
                        entry.IsRemoved
                    )
                ),
                tenantKey: entry.OrganizationId.ToString("D")
            )
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PersonnelConflictException();
        }
    }

    private sealed record TechnologyExperienceChangedV2(
        Guid PersonId,
        long Version,
        TechnologyExperience Experience,
        bool IsRemoved
    )
    {
        internal const int SchemaVersion = 2;
    }
}
