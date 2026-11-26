using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Affiliations;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel;

internal sealed partial class People : IPersonAffiliations
{
    async Task<PersonAffiliationWorkspace> IPersonAffiliations.GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        var person = await GetRequiredPersonAsync(personSlug, cancellationToken);
        var timeline = await db
            .AffiliationTimelines.AsNoTracking()
            .Include(item => item.Periods)
            .SingleOrDefaultAsync(item => item.PersonId == person.Id, cancellationToken);
        var structure = await organizationStructure.GetAsync(cancellationToken);

        return ToAffiliationWorkspace(timeline, structure.Today, AffiliationDefinitions(structure));
    }

    public Task<PersonAffiliationWorkspace> RecordAsync(
        string personSlug,
        RecordPersonAffiliation request,
        CancellationToken cancellationToken
    ) =>
        ChangeAffiliationAsync(
            personSlug,
            (timeline, definitions, _, _) =>
            {
                if (
                    !definitions.TryGetValue(request.DefinitionId, out var definition)
                    || definition.IsArchived
                )
                    throw new PersonnelValidationException(
                        "personnel.affiliation.definition-required"
                    );

                return timeline.Record(definition, request);
            },
            cancellationToken
        );

    public Task<PersonAffiliationWorkspace> EndAsync(
        string personSlug,
        Guid periodId,
        EndPersonAffiliation request,
        CancellationToken cancellationToken
    ) =>
        ChangeAffiliationAsync(
            personSlug,
            (timeline, definitions, today, _) =>
                timeline.End(periodId, request, today, definitions),
            cancellationToken
        );

    public Task<PersonAffiliationWorkspace> CancelAsync(
        string personSlug,
        Guid periodId,
        CancelPersonAffiliation request,
        CancellationToken cancellationToken
    ) =>
        ChangeAffiliationAsync(
            personSlug,
            (timeline, definitions, today, at) =>
                timeline.Cancel(periodId, request, today, at, definitions),
            cancellationToken
        );

    private async Task<PersonAffiliationWorkspace> ChangeAffiliationAsync(
        string personSlug,
        Func<
            PersonAffiliationTimeline,
            IReadOnlyDictionary<Guid, PersonAffiliationDefinition>,
            DateOnly,
            DateTimeOffset,
            PersonAffiliationChangedV1
        > change,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanViewPeopleAsync(cancellationToken);
        if (
            !await permissions.IsAllowedAsync(
                PersonnelPermissions.ManageAffiliations,
                cancellationToken
            )
        )
            throw new AccessDeniedException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var key = OrganizationStructureChangeLock.KeyFor(db.RequiredOrganization);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
        var person = await GetRequiredPersonAsync(personSlug, cancellationToken);
        if (person.RecordedProfile is null)
            throw new PersonnelValidationException(
                "personnel.affiliation.recorded-person-required"
            );

        var structure = await organizationStructure.GetAsync(cancellationToken);
        var definitions = AffiliationDefinitions(structure);
        var existing = await db
            .AffiliationTimelines.Include(item => item.Periods)
            .SingleOrDefaultAsync(item => item.PersonId == person.Id, cancellationToken);
        var timeline = existing ?? new(person.OrganizationId, person.Id);
        var audit = change(timeline, definitions, structure.Today, clock.GetUtcNow());
        if (existing is null)
            db.AffiliationTimelines.Add(timeline);

        StageHistoryEntry(person, "person.affiliation-changed", audit);
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToAffiliationWorkspace(timeline, structure.Today, definitions);
    }

    private static PersonAffiliationWorkspace ToAffiliationWorkspace(
        PersonAffiliationTimeline? timeline,
        DateOnly today,
        IReadOnlyDictionary<Guid, PersonAffiliationDefinition> definitions
    )
    {
        var periods =
            timeline
                ?.Periods.OrderByDescending(item => item.StartsOn)
                .ThenBy(item => item.Id)
                .Select(item => item.ToPeriod())
                .ToArray()
            ?? [];
        var used = periods.Select(item => item.DefinitionId).ToHashSet();

        return new(
            timeline?.Version ?? 0,
            today,
            definitions.Values.Where(item => !item.IsArchived || used.Contains(item.Id)).ToArray(),
            periods
        );
    }

    private static Dictionary<Guid, PersonAffiliationDefinition> AffiliationDefinitions(
        OrganizationStructureWorkspace structure
    )
    {
        var byId = structure.Definitions.ToDictionary(item => item.Id);
        return structure.Definitions.ToDictionary(
            item => item.Id,
            item => new PersonAffiliationDefinition(
                item.Id,
                item.Name,
                item.Kind == StructureDefinitionKind.Location
                    ? PersonAffiliationKind.Location
                    : PersonAffiliationKind.Unit,
                ParentPath(item.ParentId),
                item.ArchivedAt is not null,
                item.Kind == StructureDefinitionKind.BusinessUnit
            )
        );

        string? ParentPath(Guid? id)
        {
            var ancestors = new Stack<string>();
            while (id is { } parentId && byId.TryGetValue(parentId, out var parent))
            {
                ancestors.Push(parent.Name);
                id = parent.ParentId;
            }

            return ancestors.Count == 0 ? null : string.Join(" / ", ancestors);
        }
    }
}
