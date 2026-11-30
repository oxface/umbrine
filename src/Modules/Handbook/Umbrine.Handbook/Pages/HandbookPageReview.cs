using Umbrine.Handbook.Contracts;

namespace Umbrine.Handbook.Pages;

internal sealed record HandbookPageReview(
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
