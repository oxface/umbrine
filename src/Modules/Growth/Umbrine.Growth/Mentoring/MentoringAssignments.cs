using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.Mentoring;

internal sealed class MentoringAssignments(
    GrowthDbContext db,
    MentoringAccess access,
    ParticipantDirectory participants,
    IPersonnelDirectory people,
    GrowthAudit audit
) : IMentoringAssignments
{
    public async Task<PagedResult<MentoringSummary>> ListAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await access.RequireCoordinatorAsync(cancellationToken);
        var offset = page.Offset;
        var needle = Search(search);
        var directory = await people.ListAsync(cancellationToken);
        var matches = directory
            .Where(x => Matches(x.DisplayName, needle))
            .OrderBy(x => x.DisplayName, StringComparer.Ordinal)
            .ThenBy(x => x.Id)
            .ToArray();
        var window = matches.Skip(offset).Take(page.PageSize).ToArray();
        var ids = window.Select(x => x.Id).ToArray();
        var sets = await db
            .RoadmapParticipantSets.AsNoTracking()
            .Where(x => ids.Contains(x.PersonId))
            .ToDictionaryAsync(x => x.PersonId, cancellationToken);
        var started = await db
            .Roadmaps.AsNoTracking()
            .Where(x => ids.Contains(x.PersonId) && x.State == RoadmapState.Active)
            .Select(x => x.PersonId)
            .ToArrayAsync(cancellationToken);
        var items = window
            .Select(person =>
            {
                var set = ParticipantDirectory.Project(
                    person,
                    sets.GetValueOrDefault(person.Id),
                    directory
                );
                return new MentoringSummary(
                    person.Slug,
                    person.DisplayName,
                    set.Participants.Count(x => x.Kind == RoadmapParticipantKind.Mentor),
                    set.Participants.Count(x => x.Kind == RoadmapParticipantKind.Reader),
                    set.Participants.Count(x => !x.IsAvailable),
                    started.Contains(person.Id)
                );
            })
            .ToArray();
        return new(items, page.PageIndex, page.PageSize, matches.Length);
    }

    public async Task<RoadmapParticipantSet> GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        await access.RequireCoordinatorAsync(cancellationToken);
        return await participants.GetAsync(
            await access.FindPersonAsync(personSlug, cancellationToken),
            cancellationToken
        );
    }

    public async Task<PagedResult<MentoringCandidate>> CandidatesAsync(
        string personSlug,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await access.RequireCoordinatorAsync(cancellationToken);
        var subject = await access.FindPersonAsync(personSlug, cancellationToken);
        var offset = page.Offset;
        var needle = Search(search);
        var matches = (await people.ListAsync(cancellationToken))
            .Where(x =>
                x.Id != subject.Id
                && x.UserId.HasValue
                && x.IsAvailable
                && Matches(x.DisplayName, needle)
            )
            .ToArray();
        return new(
            matches
                .Skip(offset)
                .Take(page.PageSize)
                .Select(x => new MentoringCandidate(x.UserId!.Value, x.Id, x.DisplayName))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            matches.Length
        );
    }

    public async Task<RoadmapParticipantSet> ChangeAsync(
        string personSlug,
        ChangeRoadmapParticipant request,
        CancellationToken cancellationToken
    )
    {
        await access.RequireCoordinatorAsync(cancellationToken);
        if (!Enum.IsDefined(request.Kind))
            throw new GrowthValidationException("growth.mentoring.kind-invalid");
        var subject = await access.FindPersonAsync(personSlug, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var currentVersion = await db
            .RoadmapParticipantSets.AsNoTracking()
            .Where(x => x.PersonId == subject.Id)
            .Select(x => (long?)x.Version)
            .SingleOrDefaultAsync(cancellationToken)
            ?? 0;
        if (currentVersion != request.ExpectedVersion)
            throw new GrowthConflictException();

        var set = await db.RoadmapParticipantSets.SingleOrDefaultAsync(
            x => x.PersonId == subject.Id,
            cancellationToken
        );
        var isNew = set is null;
        if (set is null)
        {
            set = RoadmapParticipants.Create(db.RequiredOrganization, subject.Id);
        }

        set.EnsureVersion(request.ExpectedVersion);
        var existing = set.Participants.SingleOrDefault(x =>
            x.UserId == request.UserId && x.Kind == request.Kind
        );
        if (request.IsAssigned)
        {
            var person = await people.FindByUserAsync(request.UserId, cancellationToken);
            if (person is null || person.Id == subject.Id)
                throw new GrowthValidationException("growth.mentoring.participant-unavailable");
            if (existing is not null)
            {
                if (existing.ParticipantPersonId != person.Id)
                    throw new GrowthValidationException("growth.mentoring.reassign-required");
                return await participants.GetAsync(subject, cancellationToken);
            }

            set.Add(request.UserId, person.Id, person.DisplayName, request.Kind);
        }
        else
        {
            if (existing is null)
                return await participants.GetAsync(subject, cancellationToken);
            set.Remove(existing);
        }

        if (isNew)
            db.RoadmapParticipantSets.Add(set);

        var snapshot = ParticipantDirectory.Project(
            subject,
            set,
            await people.ListAsync(cancellationToken)
        );
        audit.Stage(
            "roadmap-participants",
            subject.Id,
            set.Version,
            request.IsAssigned ? "roadmap-participant.added" : "roadmap-participant.removed",
            snapshot
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GrowthConflictException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new GrowthConflictException();
        }

        await transaction.CommitAsync(cancellationToken);
        return snapshot;
    }

    public async Task<PagedResult<GrowthHistorySummary>> HistoryAsync(
        string personSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await access.RequireCoordinatorAsync(cancellationToken);
        var subject = await access.FindPersonAsync(personSlug, cancellationToken);
        return await audit.SummariesAsync(
            "roadmap-participants",
            subject.Id,
            page,
            cancellationToken
        );
    }

    public async Task<GrowthHistoryEntry> HistoryEntryAsync(
        string personSlug,
        Guid entryId,
        CancellationToken cancellationToken
    )
    {
        await access.RequireCoordinatorAsync(cancellationToken);
        var subject = await access.FindPersonAsync(personSlug, cancellationToken);
        return await audit.EntryAsync(
            "roadmap-participants",
            subject.Id,
            entryId,
            cancellationToken
        );
    }

    internal static string Search(string? search)
    {
        if (search?.Length > 200)
            throw new GrowthValidationException("collection.search.too-long");
        return search?.Trim() ?? "";
    }

    internal static bool Matches(string name, string search) =>
        name.Contains(search, StringComparison.OrdinalIgnoreCase);
}
