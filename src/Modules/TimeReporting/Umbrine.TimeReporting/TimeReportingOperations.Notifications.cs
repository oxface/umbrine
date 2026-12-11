using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    async Task<IReadOnlyList<WorkflowNotice>> IWorkflowNoticeSource.ListCurrentAsync(
        CancellationToken cancellationToken
    )
    {
        var userId = UserId;
        var person = await personnel.FindByUserAsync(userId, cancellationToken);
        var notices = new List<WorkflowNotice>();
        // Pending tasks stay actionable while decision notices cover recent workflow activity.
        var now = clock.GetUtcNow();
        var decisionWindow = now.AddDays(-45);
        if (person is not null)
        {
            await AddEntryNoticesAsync(notices, person, decisionWindow, cancellationToken);
            await AddOvertimeNoticesAsync(notices, person, decisionWindow, cancellationToken);
            await AddReportingDeadlineNoticesAsync(notices, person, now, cancellationToken);
            await AddMonthClosureNoticesAsync(notices, person, decisionWindow, cancellationToken);
        }

        await AddAbsenceReconciliationNoticesAsync(
            notices,
            person?.Id,
            decisionWindow,
            cancellationToken
        );
        await AddOvertimeApproverReassignmentNoticesAsync(notices, cancellationToken);
        await AddReviewerDesignationNoticesAsync(notices, null, cancellationToken);
        return notices.DistinctBy(item => item.Key).ToArray();
    }

    async Task<WorkflowNotice?> IWorkflowNoticeSource.FindCurrentAsync(
        WorkflowNoticeKey key,
        CancellationToken cancellationToken
    )
    {
        if (key.Kind != TimeReportingNoticeKinds.ReviewDesignation)
        {
            return (
                await ((IWorkflowNoticeSource)this).ListCurrentAsync(cancellationToken)
            ).SingleOrDefault(item => item.Key == key);
        }

        // The subject is the project, so the live recheck reads only that project's work and
        // still compares the whole key, including its blocking-episode occurrence.
        var notices = new List<WorkflowNotice>();
        await AddReviewerDesignationNoticesAsync(notices, key.SubjectId, cancellationToken);

        return notices.SingleOrDefault(item => item.Key == key);
    }

    private async Task AddEntryNoticesAsync(
        List<WorkflowNotice> notices,
        PersonnelDirectoryEntry person,
        DateTimeOffset decisionWindow,
        CancellationToken cancellationToken
    )
    {
        var reviewProjects = await projects.ListReviewedProjectIdsAsync(
            person.Id,
            cancellationToken
        );
        var rows = await db
            .Entries.AsNoTracking()
            .Where(row =>
                (
                    row.Status == WorkEntryStatus.Submitted
                    && row.PersonId != person.Id
                    && reviewProjects.Contains(row.Details.Attribution.ProjectId)
                    && !db.MonthClosures.Any(closure =>
                        closure.PersonId == row.PersonId && closure.MonthStart == row.MonthStart
                    )
                )
                || (
                    row.PersonId == person.Id
                    && (
                        row.Status == WorkEntryStatus.Approved
                        || row.Status == WorkEntryStatus.Returned
                    )
                    && row.History.Any(action => action.ActedAt >= decisionWindow)
                )
            )
            .Select(row => new
            {
                row.PersonId,
                row.MonthStart,
                row.Status,
                row.ReallocationId,
                row.Details.OriginalEntryId,
                row.Details.Attribution.ProjectId,
                row.Details.Attribution.ProjectName,
                Transition = row
                    .History.Where(action =>
                        action.Action != WorkEntryAction.ProvisionalConfirmed
                        && action.Action != WorkEntryAction.DraftSaved
                        && action.Action != WorkEntryAction.ClarificationSaved
                    )
                    .OrderByDescending(action => action.Position)
                    .FirstOrDefault(),
            })
            .ToArrayAsync(cancellationToken);

        foreach (var row in rows)
        {
            if (row.Transition is not { } action)
                continue;

            var correction = row.OriginalEntryId is not null || row.ReallocationId is not null;
            var kind = action.Action switch
            {
                WorkEntryAction.Submitted when row.Status == WorkEntryStatus.Submitted => correction
                    ? TimeReportingNoticeKinds.CorrectionReview
                    : TimeReportingNoticeKinds.Review,
                WorkEntryAction.Approved
                    when row.PersonId == person.Id && action.ActedAt >= decisionWindow => correction
                    ? TimeReportingNoticeKinds.CorrectionApproved
                    : TimeReportingNoticeKinds.Approved,
                WorkEntryAction.Returned
                    when row.PersonId == person.Id && action.ActedAt >= decisionWindow => correction
                    ? TimeReportingNoticeKinds.CorrectionReturned
                    : TimeReportingNoticeKinds.Returned,
                _ => null,
            };
            if (kind is null)
                continue;

            var reviewing = row.Status == WorkEntryStatus.Submitted;
            var month = row.MonthStart.ToString(
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture
            );
            notices.Add(
                new WorkflowNotice(
                    new(
                        kind,
                        ReportingEntryIdentity.For(row.ProjectId, row.MonthStart.DayNumber),
                        action.ActedAt.UtcTicks
                    ),
                    action.ActedAt,
                    reviewing ? WorkflowNoticePortal.Projects : WorkflowNoticePortal.Employee,
                    reviewing
                        ? $"/reviews?tab=entries&month={month}&project={row.ProjectId:D}"
                        : $"/time-reporting?month={month}",
                    row.ProjectName
                )
            );
        }
    }

    private async Task AddOvertimeNoticesAsync(
        List<WorkflowNotice> notices,
        PersonnelDirectoryEntry person,
        DateTimeOffset decisionWindow,
        CancellationToken cancellationToken
    )
    {
        var approvalProjects = await projects.ListOvertimeProjectIdsAsync(
            person.Id,
            cancellationToken
        );
        var requests = await db
            .OvertimeRequests.AsNoTracking()
            .Where(row =>
                (
                    row.Status == OvertimeStatus.Pending
                    && row.PersonId != person.Id
                    && approvalProjects.Contains(row.Work.ProjectId)
                ) || (row.PersonId == person.Id && row.DecidedAt >= decisionWindow)
            )
            .ToArrayAsync(cancellationToken);
        foreach (var row in requests)
        {
            var reviewing = row.Status == OvertimeStatus.Pending;
            var kind = row.Status switch
            {
                OvertimeStatus.Pending => row.EntryId is null
                    ? TimeReportingNoticeKinds.AdvanceOvertimeReview
                    : TimeReportingNoticeKinds.OvertimeReview,
                OvertimeStatus.Approved => TimeReportingNoticeKinds.OvertimeApproved,
                OvertimeStatus.Refused => TimeReportingNoticeKinds.OvertimeRefused,
                _ => throw new InvalidOperationException("Unexpected overtime request status."),
            };
            var month = row.AdjustmentMonth
                ?? ReportingMonth.Containing(row.Work.WorkDate).FirstDate;
            var monthAddress = month.ToString(
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture
            );
            var workDate = row.Work.WorkDate.ToString(
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture
            );
            notices.Add(
                new WorkflowNotice(
                    new(kind, row.Id),
                    row.DecidedAt ?? row.RequestedAt,
                    reviewing ? WorkflowNoticePortal.Projects : WorkflowNoticePortal.Employee,
                    reviewing
                        ? $"/reviews?tab=overtime&month={monthAddress}"
                        : $"/time-reporting?section=overtime&month={monthAddress}&day={workDate}",
                    row.Work.ProjectName
                )
            );
        }
    }

    private async Task AddOvertimeApproverReassignmentNoticesAsync(
        List<WorkflowNotice> notices,
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(ProjectPermissions.ManageCatalogue, cancellationToken)
        )
            return;

        var pending = await db
            .OvertimeRequests.AsNoTracking()
            .Where(row => row.Status == OvertimeStatus.Pending)
            .ToArrayAsync(cancellationToken);
        var awaiting = await ReadAwaitingApproverReassignmentAsync(pending, cancellationToken);
        var configured = await projects.ListDesignationTimesAsync(
            pending
                .Where(row => awaiting.ContainsKey(row.Id))
                .Select(row => row.Work.ProjectId)
                .Distinct()
                .ToArray(),
            cancellationToken
        );
        foreach (
            var project in pending
                .Where(row => awaiting.ContainsKey(row.Id))
                .GroupBy(row => row.Work.ProjectId)
        )
        {
            var latest = project.MaxBy(row => (row.RequestedAt, row.Id))!;
            var designation = awaiting[latest.Id];
            var timing = configured.GetValueOrDefault(project.Key)?.OvertimeApprover;
            var episodeStart = Later(latest.RequestedAt, timing?.EffectiveAt);
            var actionableAt = Later(latest.RequestedAt, designation?.DesignatedAt);
            var conflict = designation?.OccurrenceId;
            notices.Add(
                new WorkflowNotice(
                    new(
                        TimeReportingNoticeKinds.OvertimeApproverReassignment,
                        project.Key,
                        conflict is { } eventId
                            ? ConflictOccurrence(eventId, latest.Id)
                            : DesignationOccurrence(timing, episodeStart)
                    ),
                    conflict is null ? episodeStart : actionableAt,
                    WorkflowNoticePortal.Projects,
                    $"/projects/{project.Key:D}",
                    latest.Work.ProjectName
                )
            );
        }
    }

    /// <summary>Tells catalogue managers about submissions that only the project's sole reviewer could review.</summary>
    /// <remarks>The notice stays until another reviewer is designated or the entries are decided.
    /// Only projects with a sole reviewer and that reviewer's own submitted entries are read in
    /// detail; <paramref name="onlyProjectId"/> restricts the read to one project.</remarks>
    private async Task AddReviewerDesignationNoticesAsync(
        List<WorkflowNotice> notices,
        Guid? onlyProjectId,
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(ProjectPermissions.ManageCatalogue, cancellationToken)
        )
            return;

        var pending = db
            .Entries.AsNoTracking()
            .Where(row => row.Status == WorkEntryStatus.Submitted);
        if (onlyProjectId is { } single)
            pending = pending.Where(row => row.Details.Attribution.ProjectId == single);

        var projectIds = onlyProjectId is { } only
            ? [only]
            : await pending
                .Select(row => row.Details.Attribution.ProjectId)
                .Distinct()
                .ToArrayAsync(cancellationToken);
        var soleReviewers = await ReadSoleReviewersAsync(projectIds, cancellationToken);
        if (soleReviewers.Count == 0)
            return;

        // Cross-matching the two sets can include another project's reporter; the exact pair is
        // checked below.
        var reviewedProjects = soleReviewers.Keys.ToArray();
        var reporters = soleReviewers.Values.Distinct().ToArray();
        var submitted = await pending
            .Where(row =>
                reviewedProjects.Contains(row.Details.Attribution.ProjectId)
                && reporters.Contains(row.PersonId)
            )
            .Select(row => new
            {
                row.PersonId,
                row.Details.Attribution.ProjectId,
                row.Details.Attribution.ProjectName,
                SubmittedAt = row
                    .History.Where(action => action.Action == WorkEntryAction.Submitted)
                    .OrderByDescending(action => action.Position)
                    .Select(action => (DateTimeOffset?)action.ActedAt)
                    .FirstOrDefault(),
            })
            .ToArrayAsync(cancellationToken);
        var blocked = submitted
            .Where(row =>
                row.SubmittedAt is not null
                && soleReviewers.TryGetValue(row.ProjectId, out var reviewer)
                && reviewer == row.PersonId
            )
            .ToArray();
        var configured = await projects.ListDesignationTimesAsync(
            blocked.Select(row => row.ProjectId).Distinct().ToArray(),
            cancellationToken
        );
        foreach (var project in blocked.GroupBy(row => row.ProjectId))
        {
            var latest = project.MaxBy(row => row.SubmittedAt)!;
            var timing = configured.GetValueOrDefault(project.Key)?.Reviewers;
            var episodeStart = Later(latest.SubmittedAt!.Value, timing?.EffectiveAt);
            notices.Add(
                new WorkflowNotice(
                    new(
                        TimeReportingNoticeKinds.ReviewDesignation,
                        project.Key,
                        DesignationOccurrence(timing, episodeStart)
                    ),
                    episodeStart,
                    WorkflowNoticePortal.Projects,
                    $"/projects/{project.Key:D}",
                    latest.ProjectName
                )
            );
        }
    }

    private static DateTimeOffset Later(DateTimeOffset first, DateTimeOffset? second) =>
        second is { } value && value > first ? value : first;

    private static long DesignationOccurrence(
        ProjectDesignationTiming? timing,
        DateTimeOffset activityAt
    )
    {
        if (timing is null)
            return activityAt.UtcTicks;

        // Separate configuration changes can share a timestamp, including a clear and recurrence.
        Span<byte> identity = stackalloc byte[24];
        timing.OccurrenceId.TryWriteBytes(identity[..16]);
        BinaryPrimitives.WriteInt64BigEndian(identity[16..], activityAt.UtcTicks);
        return BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(identity));
    }

    private static long ConflictOccurrence(Guid designationId, Guid requestId)
    {
        Span<byte> identity = stackalloc byte[32];
        designationId.TryWriteBytes(identity[..16]);
        requestId.TryWriteBytes(identity[16..]);
        return BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData(identity));
    }

    private async Task AddAbsenceReconciliationNoticesAsync(
        List<WorkflowNotice> notices,
        Guid? personId,
        DateTimeOffset decisionWindow,
        CancellationToken cancellationToken
    )
    {
        var canApprove =
            await permissions.IsAllowedAsync(
                TimeReportingPermissions.ApproveAbsenceAdjustments,
                cancellationToken
            )
            && await permissions.IsAllowedAsync(
                TimeReportingPermissions.ViewCoverage,
                cancellationToken
            );
        var adjustments = await db
            .AbsenceReconciliations.AsNoTracking()
            .Where(row =>
                (canApprove && row.Status == AbsenceReconciliationStatus.Pending)
                || (row.PersonId == personId && row.ApprovedAt >= decisionWindow)
            )
            .Select(row => new
            {
                row.Id,
                row.ReportingMonth,
                row.RecordedAt,
                row.ApprovedAt,
                row.Status,
            })
            .ToArrayAsync(cancellationToken);
        foreach (var row in adjustments)
        {
            var pending = row.Status == AbsenceReconciliationStatus.Pending;
            var month = row.ReportingMonth.ToString(
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture
            );
            notices.Add(
                new WorkflowNotice(
                    new(
                        pending
                            ? TimeReportingNoticeKinds.AbsenceAdjustmentReview
                            : TimeReportingNoticeKinds.AbsenceAdjustmentApplied,
                        row.Id
                    ),
                    row.ApprovedAt ?? row.RecordedAt,
                    pending ? WorkflowNoticePortal.Organization : WorkflowNoticePortal.Employee,
                    pending ? "/?coverage=adjustments" : $"/time-reporting?month={month}",
                    month
                )
            );
        }
    }
}
