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
    long? PublishedVersion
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
    long? PublishedVersion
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

    /// <summary>Publishes the complete draft at its expected version. Requires publication authority.</summary>
    Task<HandbookPageDraft> PublishAsync(
        string slug,
        long expectedVersion,
        CancellationToken cancellationToken
    );
}
