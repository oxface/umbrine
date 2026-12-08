using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Server.Notifications;

namespace Umbrine.Server.Endpoints;

internal sealed record EmployeeNotification(
    GrowthNotification? Growth = null,
    LeaveNotification? Leave = null,
    ProbationNotification? Probation = null,
    ChecklistNotification? Checklist = null,
    EmployeeWorkflowNotice? Workflow = null
);

internal static class EmployeeNotifications
{
    internal static async Task<PagedResult<EmployeeNotification>> ListAsync(
        PageRequest page,
        IMyGrowthNotifications growth,
        IMyLeaveNotifications leave,
        IMyProbationNotifications probation,
        IMyChecklistNotifications checklists,
        WorkflowNotices workflow,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var growthItems = await growth.ListCurrentAsync(cancellationToken);
        var leaveItems = await leave.ListCurrentAsync(cancellationToken);
        var probationItems = await probation.ListCurrentAsync(cancellationToken);
        var checklistItems = await checklists.ListCurrentAsync(cancellationToken);

        var workflowItems = await workflow.ListAsync(cancellationToken);

        var timeline = growthItems
            .Select(item => new FeedEntry(
                new(Growth: item),
                item.ActivityAt,
                item.Key.SubjectId,
                (int)item.Key.Kind
            ))
            .Concat(
                leaveItems.Select(item => new FeedEntry(
                    new(Leave: item),
                    item.ActivityAt,
                    item.Key.AbsenceId,
                    (int)item.Key.Kind,
                    item.Key.Occurrence
                ))
            )
            .Concat(
                probationItems.Select(item => new FeedEntry(
                    new(Probation: item),
                    item.ActivityAt,
                    item.Key.CaseId,
                    (int)item.Key.Kind,
                    item.Key.Occurrence
                ))
            )
            .Concat(
                checklistItems.Select(item => new FeedEntry(
                    new(Checklist: item),
                    item.ActivityAt,
                    item.Key.ActivityId,
                    (int)item.Key.Purpose,
                    item.Key.Occurrence
                ))
            )
            .Concat(
                workflowItems.Select(item => new FeedEntry(
                    new(Workflow: EmployeeWorkflowNotice.From(item.Notice, item.IsRead)),
                    item.Notice.ActivityAt,
                    item.Notice.Key.SubjectId,
                    0,
                    item.Notice.Key.Occurrence,
                    item.Notice.Key.Kind
                ))
            );
        var items = timeline
            .OrderByDescending(item => item.ActivityAt)
            .ThenBy(item => item.SubjectId)
            .ThenBy(item => item.Kind)
            .ThenBy(item => item.WorkflowKind, StringComparer.Ordinal)
            .ThenBy(item => item.Occurrence)
            .Skip(offset)
            .Take(page.PageSize)
            .Select(item => item.Notice)
            .ToArray();

        return new(
            items,
            page.PageIndex,
            page.PageSize,
            growthItems.Count
                + leaveItems.Count
                + probationItems.Count
                + checklistItems.Count
                + workflowItems.Count
        );
    }

    private sealed record FeedEntry(
        EmployeeNotification Notice,
        DateTimeOffset? ActivityAt,
        Guid SubjectId,
        int Kind,
        long Occurrence = 0,
        string? WorkflowKind = null
    );
}
