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
    public HandbookPageReview? Review { get; private set; }
    public long ReviewVersion { get; private set; }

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

    internal bool SaveDraft(
        HandbookPageContent content,
        long expectedVersion,
        Guid editor,
        DateTimeOffset now
    )
    {
        RequireVersion(expectedVersion);
        if (Draft == content)
            return false;

        Draft = content;
        Version++;
        if (Review is { State: HandbookDraftReviewState.AwaitingReview } request)
            ReplaceReview(
                request with
                {
                    State = HandbookDraftReviewState.Superseded,
                    ResolvedByUserId = editor,
                    ResolvedAt = now,
                }
            );

        return true;
    }

    internal void RequestReview(
        RequestHandbookDraftReview request,
        Guid requester,
        string requesterName,
        string reviewerName,
        DateTimeOffset now
    )
    {
        RequireVersion(request.ExpectedVersion);
        if (Review?.Id != request.ExpectedReviewId || Review?.State != request.ExpectedReviewState)
            throw new HandbookConflictException();
        if (PublishedVersion == Version)
            throw new HandbookValidationException("handbook.review.unpublished-draft-required");

        ReplaceReview(
            new(
                Guid.CreateVersion7(now),
                Version,
                requester,
                requesterName,
                request.ReviewerUserId,
                reviewerName,
                now,
                HandbookDraftReviewState.AwaitingReview
            )
        );
    }

    internal void ReturnReview(ReturnHandbookDraftReview request, Guid reviewer, DateTimeOffset now)
    {
        RequireVersion(request.ExpectedVersion);
        if (
            Review is not { State: HandbookDraftReviewState.AwaitingReview } pending
            || pending.Id != request.ReviewId
        )
            throw new HandbookConflictException();

        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > 2000)
            throw new HandbookValidationException("handbook.review.reason-invalid");

        ReplaceReview(
            pending with
            {
                State = HandbookDraftReviewState.Returned,
                ResolvedAt = now,
                ResolvedByUserId = reviewer,
                ResolvedByName = pending.ReviewerName,
                Reason = reason,
            }
        );
    }

    internal bool Publish(
        long expectedVersion,
        Guid publisher,
        string? publisherName,
        DateTimeOffset now
    )
    {
        RequireVersion(expectedVersion);
        Draft.RequirePublicationContent();
        if (PublishedVersion == Version)
            return false;

        Published = Draft.Snapshot();
        PublishedAt = now;
        Version++;
        PublishedVersion = Version;
        if (Review is { State: HandbookDraftReviewState.AwaitingReview } request)
            ReplaceReview(
                request with
                {
                    State = HandbookDraftReviewState.Published,
                    ResolvedAt = now,
                    ResolvedByUserId = publisher,
                    ResolvedByName = publisherName,
                    PublishedVersion = PublishedVersion,
                }
            );

        return true;
    }

    private void ReplaceReview(HandbookPageReview review)
    {
        Review = review;
        ReviewVersion++;
    }

    private void RequireVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new HandbookConflictException();
    }

    [GeneratedRegex("\\A[a-z0-9]+(?:-[a-z0-9]+)*\\z", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();
}
