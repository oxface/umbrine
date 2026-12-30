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
            await new ReviewDraftTranscript(
                db,
                contexts,
                conversation
            ).LastProposalPromptVersionAsync(cancellationToken),
            input
                .Review.Contributions.SingleOrDefault(x =>
                    x.ParticipantId == conversation.ParticipantId && x.SubmittedAt is null
                )
                ?.Version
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
        var visibleContributions = review
            .Contributions.Where(x => x.SubmittedAt is not null)
            .ToArray();
        var visibleVersions = visibleContributions
            .GroupBy(x => x.ParticipantId)
            .Select(group => new { ParticipantId = group.Key, Version = group.Max(x => x.Version) })
            .ToArray();
        var reports = db.ReviewCoverageReports.AsNoTracking().Where(x => x.ReviewId == review.Id);
        var admitted = reports.Where(x =>
            x.ParticipantId != null && x.OwnerId == userId
            || x.ParticipantId == null && canSeeCombined
        );
        foreach (var visible in visibleVersions)
            admitted = admitted.Union(
                reports.Where(x =>
                    x.ParticipantId == visible.ParticipantId
                    && x.Content.RootElement.GetProperty("ContributionVersion").GetInt64()
                        <= visible.Version
                )
            );

        // Admit the analyzed revision in SQL before reading its retained private material.
        var rows = await admitted.OrderBy(x => x.Id).ToArrayAsync(cancellationToken);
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
