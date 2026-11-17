using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.PerformanceReviews.Assistance;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    private static string CoverageKey(ReviewCoverageContext source) =>
        Convert.ToHexStringLower(
            SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(source, JsonSerializerOptions.Web))
        );

    private async Task<PerformanceReviewDetail> AttachCoverageAsync(
        ReviewDraftConversationRow conversation,
        ReviewDraftInput input,
        ReviewCoverageProposal proposal,
        CancellationToken cancellationToken
    )
    {
        var row = await RequiredAsync(conversation.ReviewId, cancellationToken);
        var access = await AdmitAsync(row, cancellationToken);
        var report = new AppliedReviewCoverage(
            Guid.CreateVersion7(clock.GetUtcNow()),
            conversation.ParticipantId,
            new(access.UserId, access.Name),
            clock.GetUtcNow(),
            false,
            input.Coverage!,
            proposal,
            conversation.Model,
            await new ReviewDraftTranscript(db, conversation).LastProposalPromptVersionAsync(
                cancellationToken
            )
        );
        db.ReviewCoverageReports.Add(
            new()
            {
                OrganizationId = row.OrganizationId,
                ReviewId = row.Id,
                Id = report.Id,
                OwnerId = access.UserId,
                ParticipantId = conversation.ParticipantId,
                SourceKey = conversation.SourceKey,
                Content = JsonSerializer.SerializeToDocument(report),
            }
        );
        row = await LockAsync(row.Id, cancellationToken);
        row.Version++;
        return await PersistAsync(row, access, "review.coverage-attached", "", cancellationToken);
    }

    private async Task<AppliedReviewCoverage[]> CoverageReportsAsync(
        PerformanceReviewDetail review,
        Guid userId,
        bool canSeeCombined,
        CancellationToken cancellationToken
    )
    {
        var visibleParticipants = review
            .Contributions.Where(x => x.SubmittedAt is not null)
            .Select(x => x.ParticipantId)
            .Distinct()
            .ToArray();
        var rows = await db
            .ReviewCoverageReports.AsNoTracking()
            .Where(x =>
                x.ReviewId == review.Id
                && (
                    x.ParticipantId != null
                        && (
                            x.OwnerId == userId
                            || visibleParticipants.Contains(x.ParticipantId.Value)
                        )
                    || x.ParticipantId == null && canSeeCombined
                )
            )
            .OrderBy(x => x.Id)
            .ToArrayAsync(cancellationToken);
        return rows.Select(row =>
            {
                var report = row.Content.Deserialize<AppliedReviewCoverage>()!;
                var current = ReviewCoverageSources.Capture(
                    report.Source.Kind,
                    report.ParticipantId,
                    review
                );
                return report with { IsOutdated = CoverageKey(current) != row.SourceKey };
            })
            .ToArray();
    }
}

internal sealed class ReviewCoverageReportRow
{
    public Guid OrganizationId { get; set; }
    public Guid ReviewId { get; set; }
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public Guid? ParticipantId { get; set; }
    public string SourceKey { get; set; } = "";
    public JsonDocument Content { get; set; } = null!;
}
