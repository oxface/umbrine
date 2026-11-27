using System.Text.RegularExpressions;
using Umbrine.Handbook.Contracts;

namespace Umbrine.Handbook.Pages;

internal sealed partial class HandbookPage
{
    internal const int SlugLimit = 63;

    private HandbookPage() { }

    public Guid OrganizationId { get; private init; }
    public Guid Id { get; private init; }
    public string Slug { get; private init; } = "";
    public HandbookPageContent Draft { get; private set; } = null!;
    public HandbookPageContent? Published { get; private set; }
    public long Version { get; private set; } = 1;
    public DateTimeOffset? PublishedAt { get; private set; }
    public long? PublishedVersion { get; private set; }

    internal static HandbookPage Create(
        Guid organizationId,
        Guid id,
        string slug,
        HandbookPageContent content
    )
    {
        if (slug.Length > SlugLimit || slug == "calendar" || !SlugPattern().IsMatch(slug))
            throw new HandbookValidationException("handbook.page.slug-invalid");

        return new()
        {
            OrganizationId = organizationId,
            Id = id,
            Slug = slug,
            Draft = content,
        };
    }

    internal bool SaveDraft(HandbookPageContent content, long expectedVersion)
    {
        RequireVersion(expectedVersion);
        if (Draft == content)
            return false;

        Draft = content;
        Version++;
        return true;
    }

    internal bool Publish(long expectedVersion, DateTimeOffset now)
    {
        RequireVersion(expectedVersion);
        Draft.RequirePublicationContent();
        if (PublishedVersion == Version)
            return false;

        Published = Draft.Snapshot();
        PublishedAt = now;
        Version++;
        PublishedVersion = Version;
        return true;
    }

    private void RequireVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new HandbookConflictException();
    }

    [GeneratedRegex("\\A[a-z0-9]+(?:-[a-z0-9]+)*\\z", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();
}
