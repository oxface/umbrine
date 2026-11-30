using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Contracts;
using Umbrine.Handbook.Persistence;

namespace Umbrine.Handbook.Pages;

internal sealed partial class HandbookAuthoring(
    HandbookDbContext db,
    IBusinessPermissions permissions,
    IBusinessResponsibilityReadiness readiness,
    IOrganizationMemberDirectory members,
    IActorContextAccessor actors,
    TimeProvider clock
) : IHandbookAuthoring
{
    public async Task<HandbookAuthoringCatalogue> ListAsync(CancellationToken cancellationToken)
    {
        var (canManageDrafts, canPublish) = await GetAuthoringCapabilitiesAsync(cancellationToken);
        var pages = await db
            .Pages.AsNoTracking()
            .OrderBy(page => page.Draft.Section)
            .ThenBy(page => page.Draft.Position)
            .ThenBy(page => page.Draft.Title)
            .ThenBy(page => page.Slug)
            .Select(page => new HandbookDraftSummary(
                page.Slug,
                page.Draft.Title,
                page.Draft.Section,
                page.Draft.Position,
                page.Version,
                page.PublishedVersion,
                page.Review == null ? null : page.Review.State,
                page.Review != null && page.Review.State == HandbookDraftReviewState.AwaitingReview
                    ? page.Review.ReviewerUserId
                    : null
            ))
            .ToArrayAsync(cancellationToken);

        return new(canManageDrafts, canPublish, pages);
    }

    public async Task<HandbookPageDraft> GetAsync(string slug, CancellationToken cancellationToken)
    {
        await GetAuthoringCapabilitiesAsync(cancellationToken);
        var page =
            await db
                .Pages.AsNoTracking()
                .SingleOrDefaultAsync(page => page.Slug == slug, cancellationToken)
            ?? throw new HandbookPageNotFoundException();

        return ToDraft(page);
    }

    public async Task<HandbookPageDraft> CreateAsync(
        CreateHandbookPage request,
        CancellationToken cancellationToken
    )
    {
        await EnsureAllowedAsync(HandbookPermissions.ManageDrafts, cancellationToken);
        var content = HandbookPageContent.Create(
            request.Title,
            request.Section,
            request.Position,
            request.Markdown
        );
        var page = HandbookPage.Create(
            db.RequiredOrganization,
            Guid.CreateVersion7(clock.GetUtcNow()),
            request.Slug,
            content
        );

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Pages.Add(page);
        await SaveAsync(page, null, "handbook.page-created", cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToDraft(page);
    }

    public async Task<HandbookPageDraft> SaveDraftAsync(
        string slug,
        SaveHandbookPageDraft request,
        CancellationToken cancellationToken
    )
    {
        await EnsureAllowedAsync(HandbookPermissions.ManageDrafts, cancellationToken);
        var content = HandbookPageContent.Create(
            request.Title,
            request.Section,
            request.Position,
            request.Markdown
        );
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var page = await GetTrackedPageAsync(slug, cancellationToken);
        var before = CaptureSnapshot(page);
        if (page.SaveDraft(content, request.ExpectedVersion, CurrentUserId, clock.GetUtcNow()))
        {
            await SaveAsync(page, before, "handbook.page-draft-saved", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return ToDraft(page);
    }

    public async Task<HandbookPageDraft> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    )
    {
        await EnsureAllowedAsync(HandbookPermissions.Publish, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var page = await GetTrackedPageAsync(slug, cancellationToken);
        var before = CaptureSnapshot(page);
        var publisherName = page.Review is { State: HandbookDraftReviewState.AwaitingReview }
            ? (await ReadCurrentMemberAsync(cancellationToken)).DisplayName
            : null;
        if (page.Publish(expectedVersion, CurrentUserId, publisherName, clock.GetUtcNow()))
        {
            await SaveAsync(page, before, "handbook.page-published", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return ToDraft(page);
    }

    private Guid CurrentUserId => Guid.Parse(actors.Current.RequireIdentifiedActor().Id!.Value);

    private async Task<OrganizationMember> ReadCurrentMemberAsync(
        CancellationToken cancellationToken
    ) =>
        await members.FindAsync(CurrentUserId, cancellationToken) is { IsActive: true } member
            ? member
            : throw new AccessDeniedException();

    private async Task<(bool CanManageDrafts, bool CanPublish)> GetAuthoringCapabilitiesAsync(
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var canManageDrafts = grants.Contains(HandbookPermissions.ManageDrafts);
        var canPublish = grants.Contains(HandbookPermissions.Publish);
        if (!canManageDrafts && !canPublish)
            throw new AccessDeniedException();

        return (canManageDrafts, canPublish);
    }

    private async Task EnsureAllowedAsync(string permission, CancellationToken cancellationToken)
    {
        if (!await permissions.IsAllowedAsync(permission, cancellationToken))
            throw new AccessDeniedException();
    }

    private async Task<HandbookPage> GetTrackedPageAsync(
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.Pages.SingleOrDefaultAsync(page => page.Slug == slug, cancellationToken)
        ?? throw new HandbookPageNotFoundException();

    private static HandbookPageDraft ToDraft(HandbookPage page) =>
        new(
            page.Slug,
            page.Draft.Title,
            page.Draft.Section,
            page.Draft.Position,
            page.Draft.Markdown,
            page.Version,
            page.PublishedVersion,
            ToDraftReview(page.Review)
        );

    private static HandbookDraftReview? ToDraftReview(HandbookPageReview? review) =>
        review is null
            ? null
            : new(
                review.Id,
                review.DraftVersion,
                review.RequestedByUserId,
                review.RequestedByName,
                review.ReviewerUserId,
                review.ReviewerName,
                review.RequestedAt,
                review.State,
                review.ResolvedAt,
                review.ResolvedByUserId,
                review.ResolvedByName,
                review.Reason,
                review.PublishedVersion
            );

    private static JsonElement CaptureSnapshot(HandbookPage page) =>
        JsonSerializer.SerializeToElement(
            new
            {
                page.OrganizationId,
                page.Id,
                page.Slug,
                page.Version,
                page.PublishedVersion,
                page.PublishedAt,
                page.Draft,
                page.Published,
                page.Review,
            }
        );

    private async Task SaveAsync(
        HandbookPage page,
        JsonElement? before,
        string action,
        CancellationToken cancellationToken
    )
    {
        var now = clock.GetUtcNow();
        new EfAudit<HandbookDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "handbook",
                action,
                "page",
                page.Id.ToString("D"),
                "accepted",
                2,
                JsonSerializer.SerializeToElement(
                    new { Before = before, After = CaptureSnapshot(page) }
                ),
                tenantKey: page.OrganizationId.ToString("D")
            )
        );

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HandbookConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: HandbookPageConfiguration.SlugIndex
                    }
            )
        {
            throw new HandbookConflictException("handbook.page.slug-unavailable");
        }
    }
}
