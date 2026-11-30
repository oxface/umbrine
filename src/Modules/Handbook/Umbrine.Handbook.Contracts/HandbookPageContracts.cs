using System.Text.Json.Serialization;

namespace Umbrine.Handbook.Contracts;

public static class HandbookPermissions
{
    public const string ManageDrafts = "handbook.pages.manage-drafts";
    public const string Publish = "handbook.pages.publish";
}

public sealed record HandbookPageSummary(string Slug, string Title, string Section, int Position);

public sealed record PublishedHandbookPage(
    string Slug,
    string Title,
    string Section,
    int Position,
    string Markdown,
    long Version
);

public sealed record HandbookDraftSummary(
    string Slug,
    string Title,
    string Section,
    int Position,
    long Version,
    long? PublishedVersion,
    HandbookDraftReviewState? ReviewState = null,
    Guid? PendingReviewerUserId = null
);

public sealed record HandbookAuthoringCatalogue(
    bool CanManageDrafts,
    bool CanPublish,
    IReadOnlyList<HandbookDraftSummary> Pages
);

public sealed record HandbookPageDraft(
    string Slug,
    string Title,
    string Section,
    int Position,
    string Markdown,
    long Version,
    long? PublishedVersion,
    HandbookDraftReview? Review = null
);

public sealed record CreateHandbookPage(
    string Slug,
    string Title,
    string Section,
    int Position,
    string Markdown
);

public sealed record SaveHandbookPageDraft(
    string Title,
    string Section,
    int Position,
    string Markdown,
    long ExpectedVersion
);

public sealed record PublishHandbookPage(long ExpectedVersion);

[JsonConverter(typeof(JsonStringEnumConverter<HandbookDraftReviewState>))]
public enum HandbookDraftReviewState
{
    AwaitingReview = 1,
    Returned = 2,
    Superseded = 3,
    Published = 4,
}

public sealed record HandbookReviewPublisher(
    Guid UserId,
    string DisplayName,
    IReadOnlyList<string> RoleNames
);

public sealed record HandbookDraftReview(
    Guid Id,
    long DraftVersion,
    Guid RequestedByUserId,
    string RequestedByName,
    Guid ReviewerUserId,
    string ReviewerName,
    DateTimeOffset RequestedAt,
    HandbookDraftReviewState State,
    DateTimeOffset? ResolvedAt = null,
    Guid? ResolvedByUserId = null,
    string? ResolvedByName = null,
    string? Reason = null,
    long? PublishedVersion = null
);

public sealed record RequestHandbookDraftReview(
    Guid ReviewerUserId,
    long ExpectedVersion,
    Guid? ExpectedReviewId = null,
    HandbookDraftReviewState? ExpectedReviewState = null
);

public sealed record ReturnHandbookDraftReview(Guid ReviewId, long ExpectedVersion, string Reason);

/// <summary>Supplies current published pages to active members of the selected organization.</summary>
public interface IHandbookReader
{
    /// <summary>Lists published page metadata in section and page order.</summary>
    Task<IReadOnlyList<HandbookPageSummary>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Reads a published snapshot. Unpublished and unknown pages are both absent.</summary>
    Task<PublishedHandbookPage> GetAsync(string slug, CancellationToken cancellationToken);
}

/// <summary>
/// Manages the selected organization's Handbook drafts and explicitly replaces published snapshots.
/// Mutations atomically save the page change and attributable business history.
/// </summary>
public interface IHandbookAuthoring
{
    /// <summary>Lists current drafts and effective authoring capabilities for editors or publishers.</summary>
    Task<HandbookAuthoringCatalogue> ListAsync(CancellationToken cancellationToken);

    /// <summary>Loads the current draft for an editor or publisher.</summary>
    Task<HandbookPageDraft> GetAsync(string slug, CancellationToken cancellationToken);

    /// <summary>Creates the first draft at a new immutable slug. Requires draft management.</summary>
    Task<HandbookPageDraft> CreateAsync(
        CreateHandbookPage request,
        CancellationToken cancellationToken
    );

    /// <summary>Updates the draft at its expected version. Requires draft management.</summary>
    Task<HandbookPageDraft> SaveDraftAsync(
        string slug,
        SaveHandbookPageDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists other active members with effective publication authority. Requires draft management.</summary>
    Task<IReadOnlyList<HandbookReviewPublisher>> ListReviewPublishersAsync(
        CancellationToken cancellationToken
    );

    /// <summary>Requests review of the current saved revision for an eligible publisher. Requires draft management.</summary>
    /// <remarks>Supply the current review identity and state to acknowledge replacement. Stale revisions or requests are rejected.</remarks>
    Task<HandbookPageDraft> RequestReviewAsync(
        string slug,
        RequestHandbookDraftReview request,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the specified current request with a reason. Requires the named publisher and current publication authority.</summary>
    /// <remarks>Stale revisions and replaced or closed requests are rejected.</remarks>
    Task<HandbookPageDraft> ReturnReviewAsync(
        string slug,
        ReturnHandbookDraftReview request,
        CancellationToken cancellationToken
    );

    /// <summary>Publishes the complete draft at its expected version. Requires publication authority.</summary>
    /// <remarks>Any authorized publisher may publish. Publication also closes an open review for that revision.</remarks>
    Task<HandbookPageDraft> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );
}
