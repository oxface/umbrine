using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Hiring.Openings.Preparation;

internal sealed class OpeningPreparationService(
    HiringDbContext db,
    OpeningAuthorization authorization,
    OpeningSources sources,
    IPersonnelDirectory people,
    IActorContextAccessor actors,
    TimeProvider clock
) : IOpeningPreparationService
{
    public async Task<OpeningPreparationDetail> GetAsync(
        string openingSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewOpeningsAsync(cancellationToken);
        var opening = await GetOpeningAsync(openingSlug, cancellationToken);
        var preparation = await OpeningPreparationQueries
            .ForOpening(db, opening.Id)
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        var team = await people.ListByIdAsync(
            Referenced(preparation?.CoordinatorPersonId, preparation?.ReviewerPersonId),
            cancellationToken
        );
        return await GetDetailAsync(
            await ResolveOpeningAsync(opening, cancellationToken),
            preparation,
            team,
            cancellationToken
        );
    }

    public async Task<PagedResult<OpeningTeamPerson>> ListPeopleAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        var matches = await people.ListAvailableAsync(search, page, cancellationToken);
        return new(
            matches.Items.Select(ToPerson).ToArray(),
            matches.PageIndex,
            matches.PageSize,
            matches.TotalCount
        );
    }

    public async Task<OpeningPreparationDetail> SaveTeamAsync(
        string openingSlug,
        SaveOpeningTeam request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var opening = await GetOpeningAsync(openingSlug, cancellationToken);
        var preparation = await GetPreparationAsync(opening.Id, cancellationToken);
        preparation.EnsureVersionMatches(request.ExpectedVersion);
        var team = await people.ListByIdAsync(
            Referenced(request.CoordinatorPersonId, request.ReviewerPersonId),
            cancellationToken
        );
        EnsurePersonAvailable(request.CoordinatorPersonId, preparation.CoordinatorPersonId, team);
        EnsurePersonAvailable(request.ReviewerPersonId, preparation.ReviewerPersonId, team);
        preparation.AssignTeam(request, clock.GetUtcNow());
        if (db.Entry(preparation).State == EntityState.Detached)
            db.OpeningPreparations.Add(preparation);
        var detail = await GetDetailAsync(
            await ResolveOpeningAsync(opening, cancellationToken),
            preparation,
            team,
            cancellationToken
        );
        StageHistory(opening.Id, "opening.team-assigned", new { Preparation = detail });
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    public async Task<OpeningPreparationDetail> RecordReviewAsync(
        string openingSlug,
        RecordOpeningPreparationReview request,
        CancellationToken cancellationToken
    )
    {
        if (!await authorization.CanReviewAsync(cancellationToken))
            throw new AccessDeniedException();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var opening = await OpeningPreparationQueries.LockOpeningForReviewAsync(
            db,
            openingSlug,
            cancellationToken
        );
        var preparation = await GetPreparationAsync(opening.Id, cancellationToken);
        preparation.EnsureVersionMatches(request.ExpectedVersion);
        var team = await people.ListByIdAsync(
            Referenced(preparation.CoordinatorPersonId, preparation.ReviewerPersonId),
            cancellationToken
        );
        var reviewer = team.SingleOrDefault(person =>
            person.Id == preparation.ReviewerPersonId
            && person.IsAvailable
            && person.UserId == CurrentUserId
        );
        if (reviewer is null)
            throw new AccessDeniedException();
        await sources.LockAsync([opening.ToDraft()], cancellationToken);
        var basis = await ResolveOpeningAsync(opening, cancellationToken);
        var fingerprint = OpeningPreparationBasis.Fingerprint(basis, preparation.ReviewerPersonId);
        if (
            basis.Version != request.ExpectedOpeningVersion
            || basis.SourceVersion != request.ExpectedSourceVersion
            || fingerprint != request.ExpectedFingerprint
        )
            throw new HiringConflictException();
        preparation.RecordReview(
            reviewer.Id,
            CurrentUserId,
            reviewer.DisplayName,
            fingerprint,
            request.Comment,
            clock.GetUtcNow()
        );
        if (db.Entry(preparation).State == EntityState.Detached)
            db.OpeningPreparations.Add(preparation);
        var detail = await GetDetailAsync(basis, preparation, team, cancellationToken);
        StageHistory(
            opening.Id,
            "opening.preparation-reviewed",
            new { Preparation = detail, Opening = basis }
        );
        await SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return detail;
    }

    private Guid CurrentUserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParse(actor.Id!.Value, out var userId)
            ? userId
            : throw new AccessDeniedException();

    private async Task<Opening> GetOpeningAsync(string slug, CancellationToken cancellationToken) =>
        await OpeningsQueries
            .ForSlug(db, slug)
            .AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new OpeningNotFoundException();

    private async Task<OpeningPreparation> GetPreparationAsync(
        Guid openingId,
        CancellationToken cancellationToken
    )
    {
        var row = await OpeningPreparationQueries
            .ForOpening(db, openingId)
            .SingleOrDefaultAsync(cancellationToken);
        if (row is not null)
            return row;
        return OpeningPreparation.Create(db.RequiredOrganization, openingId);
    }

    private async Task<OpeningDetail> ResolveOpeningAsync(
        Opening opening,
        CancellationToken cancellationToken
    )
    {
        var source = await sources.ResolveAsync(opening.ToDraft(), cancellationToken);
        return new(
            opening.UrlSlug,
            opening.Version,
            opening.ToDraft(),
            OpeningSources.Version(source),
            source
        );
    }

    private async Task<OpeningPreparationDetail> GetDetailAsync(
        OpeningDetail opening,
        OpeningPreparation? preparation,
        IReadOnlyList<PersonnelDirectoryEntry> team,
        CancellationToken cancellationToken
    )
    {
        OpeningTeamPerson? Find(Guid? id) =>
            id is null ? null
            : team.SingleOrDefault(person => person.Id == id) is { } person ? ToPerson(person)
            : new(id.Value, "", id.Value.ToString("D"), false, false);
        var reviewerId = preparation?.ReviewerPersonId;
        var fingerprint = OpeningPreparationBasis.Fingerprint(opening, reviewerId);
        var reviewer = team.SingleOrDefault(person => person.Id == reviewerId);
        var canReview =
            reviewer is { IsAvailable: true }
            && reviewer.UserId == CurrentUserId
            && await authorization.CanReviewAsync(cancellationToken);
        return new(
            preparation?.Version ?? 0,
            opening.Version,
            opening.SourceVersion,
            fingerprint,
            preparation?.Status(fingerprint) ?? OpeningPreparationStatus.NotReviewed,
            Find(preparation?.CoordinatorPersonId),
            Find(reviewerId),
            preparation?.ReviewedAt is { } at
                ? new(
                    preparation.ReviewedByPersonId!.Value,
                    preparation.ReviewedByUserId!.Value,
                    preparation.ReviewedByName,
                    at,
                    preparation.ReviewComment
                )
                : null,
            canReview
        );
    }

    private static OpeningTeamPerson ToPerson(PersonnelDirectoryEntry person) =>
        new(
            person.Id,
            person.Slug,
            person.DisplayName,
            person.IsAvailable,
            person.UserId is not null
        );

    // The team references at most a coordinator and a reviewer; only they are read from Personnel.
    private static Guid[] Referenced(Guid? coordinatorPersonId, Guid? reviewerPersonId) =>
        new[] { coordinatorPersonId, reviewerPersonId }.OfType<Guid>().Distinct().ToArray();

    private static void EnsurePersonAvailable(
        Guid? requested,
        Guid? existing,
        IReadOnlyList<PersonnelDirectoryEntry> team
    )
    {
        if (
            requested is not null
            && requested != existing
            && !team.Any(person => person.Id == requested && person.IsAvailable)
        )
            throw new HiringValidationException("hiring.preparation.person-unavailable");
    }

    private void StageHistory(Guid openingId, string action, object payload)
    {
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                action,
                "opening",
                openingId.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(payload),
                tenantKey: db.RequiredOrganizationKey
            )
        );
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new HiringConflictException();
        }
    }
}
