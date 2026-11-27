using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth;

internal sealed class GrowthInbox(
    ObjectiveReviews.ObjectiveReviews objectives,
    PerformanceReviews.PerformanceReviews reviews,
    IPersonnelDirectory people
) : IMyGrowthInbox
{
    public async Task<PagedResult<GrowthInboxItem>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var reminders = await reviews.PreparationRemindersAsync(cancellationToken);
        var reminderItems = reminders.Skip(page.Offset).Take(page.PageSize).ToArray();
        var pendingObjectives = await objectives.PendingInboxWorkAsync(cancellationToken);
        var pendingAssessments = await reviews.PendingInboxWorkAsync(cancellationToken);
        var pending = pendingObjectives.Concat(pendingAssessments);
        var count = await pending.CountAsync(cancellationToken);
        var rows = await pending
            .OrderByDescending(x => x.Id)
            .ThenBy(x => x.Action)
            .Skip(Math.Max(0, page.Offset - reminders.Count))
            .Take(page.PageSize - reminderItems.Length)
            .ToArrayAsync(cancellationToken);
        var directory = rows.Any(x => x.ObjectiveSlug != null)
            ? (await people.ListAsync(cancellationToken)).ToDictionary(x => x.Id)
            : [];

        var items = rows.Select(row => new GrowthInboxItem(
                row.Id,
                row.Action,
                row.Title,
                row.ReviewId.HasValue
                    ? row.DisplayName
                    : directory.GetValueOrDefault(row.PersonId)?.DisplayName ?? "",
                row.ObjectiveSlug,
                row.ReviewId is { } reviewId
                    ? new(
                        reviewId,
                        row.StageName,
                        row.NeedsRevision,
                        row.DueOn,
                        row.SkillCount,
                        row.RecordedCount
                    )
                    : null
            ))
            .ToArray();
        return new(
            [.. reminderItems, .. items],
            page.PageIndex,
            page.PageSize,
            count + reminders.Count
        );
    }
}

/// <summary>Scalar projection for paging objective work and assessments together in the Growth store.</summary>
internal sealed class GrowthInboxRow
{
    public Guid Id { get; init; }
    public GrowthInboxAction Action { get; init; }
    public Guid PersonId { get; init; }
    public string Title { get; init; } = "";
    public string? ObjectiveSlug { get; init; }
    public Guid? ReviewId { get; init; }
    public string DisplayName { get; init; } = "";
    public string StageName { get; init; } = "";
    public bool NeedsRevision { get; init; }
    public Guid? SubmissionId { get; init; }
    public DateOnly? DueOn { get; init; }
    public DateTimeOffset? ActivityAt { get; init; }
    public int SkillCount { get; init; }
    public int RecordedCount { get; init; }
}
