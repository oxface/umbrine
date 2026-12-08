using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences
{
    /// <summary>Projects only live work and relevant decisions using the current member's access.</summary>
    internal async Task<(
        Guid UserId,
        IReadOnlyList<LeaveNotification> Items
    )> CurrentNotificationsAsync(CancellationToken cancellationToken, Guid? absenceId = null)
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var userId = UserId;
        var canApprove = grants.Contains(AbsencePermissions.Approve);
        var assigned = await PendingLeaveAssignments(userId, canApprove, absenceId)
            .Select(item => new
            {
                item.Row.Id,
                item.PersonName,
                item.Row.Period.StartOn,
                item.Row.Period.EndOn,
                item.Row.CoverageAssignment,
                item.CanApprove,
                item.CanCover,
            })
            .ToArrayAsync(cancellationToken);
        var outcomes = await (
            from row in db.Absences.AsNoTracking()
            join person in db.People.AsNoTracking()
                on new { row.OrganizationId, Id = row.PersonId } equals new
                {
                    person.OrganizationId,
                    person.Id,
                }
            where
                (absenceId == null || row.Id == absenceId)
                && row.Kind == AbsenceKind.Leave
                && row.NotificationOutcomeVersion != null
                && person.RecordedProfile != null
                && (
                    (
                        person.LinkedUserId == userId
                        && (
                            row.Status == AbsenceStatus.Rejected
                            || row.Status == AbsenceStatus.Confirmed
                            || (
                                row.Status == AbsenceStatus.Pending
                                && row.CoverageDecision == AbsenceDecision.Declined
                            )
                        )
                    )
                    || (
                        row.Status == AbsenceStatus.Cancelled
                        && (
                            row.CoveringUserId == userId
                            || (
                                canApprove
                                && EF.Property<Guid[]>(row, "ApproverUserIds").Contains(userId)
                            )
                        )
                    )
                )
            select new
            {
                row.Id,
                PersonName = person.RecordedProfile!.DisplayName,
                row.Period.StartOn,
                row.Period.EndOn,
                row.Status,
                row.NotificationOutcomeVersion,
            }
        ).ToArrayAsync(cancellationToken);

        var notices = new List<LeaveNotification>();
        foreach (var item in assigned)
        {
            if (item.CanApprove)
                notices.Add(
                    new(
                        new(LeaveNotificationKind.ApprovalRequested, item.Id, 1),
                        item.PersonName,
                        item.StartOn,
                        item.EndOn!.Value
                    )
                );

            if (item.CanCover)
                notices.Add(
                    new(
                        new(
                            LeaveNotificationKind.CoverageRequested,
                            item.Id,
                            item.CoverageAssignment
                        ),
                        item.PersonName,
                        item.StartOn,
                        item.EndOn!.Value
                    )
                );
        }

        foreach (var item in outcomes)
        {
            var kind = item.Status switch
            {
                AbsenceStatus.Rejected => LeaveNotificationKind.LeaveRejected,
                AbsenceStatus.Confirmed => LeaveNotificationKind.LeaveConfirmed,
                AbsenceStatus.Cancelled => LeaveNotificationKind.LeaveCancelled,
                _ => LeaveNotificationKind.CoverageDeclined,
            };
            notices.Add(
                new(
                    new(kind, item.Id, item.NotificationOutcomeVersion!.Value),
                    item.PersonName,
                    item.StartOn,
                    item.EndOn!.Value
                )
            );
        }

        await DateNotificationsAsync(notices, cancellationToken);
        return (
            userId,
            notices
                .OrderBy(item => item.Key.Kind)
                .ThenByDescending(item => item.Key.AbsenceId)
                .ToArray()
        );
    }

    private async Task DateNotificationsAsync(
        List<LeaveNotification> notices,
        CancellationToken cancellationToken
    )
    {
        if (notices.Count == 0)
            return;

        var keys = notices.Select(row => row.Key.AbsenceId.ToString("D")).Distinct().ToArray();
        var events = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(entry => entry.SubjectType == "absence" && keys.Contains(entry.SubjectKey))
            .Select(entry => new
            {
                entry.SubjectKey,
                entry.Action,
                Version = entry.Details.GetProperty(nameof(AbsenceDetail.Version)).GetInt64(),
                entry.OccurredAt,
            })
            .ToArrayAsync(cancellationToken);
        var recordedAt = events
            .GroupBy(entry => (entry.SubjectKey, entry.Version))
            .ToDictionary(
                group => group.Key,
                group => (DateTimeOffset?)group.Max(entry => entry.OccurredAt)
            );
        var coverageAssignedAt = events
            .Where(entry => entry.Action == "absence.coverer-changed")
            .GroupBy(entry => entry.SubjectKey)
            .SelectMany(group =>
                group
                    .OrderBy(entry => entry.Version)
                    .Select(
                        (entry, index) =>
                            (Key: (entry.SubjectKey, Occurrence: 2L + index), entry.OccurredAt)
                    )
            )
            .ToDictionary(entry => entry.Key, entry => (DateTimeOffset?)entry.OccurredAt);

        for (var index = 0; index < notices.Count; index++)
        {
            var notice = notices[index];
            var key = (notice.Key.AbsenceId.ToString("D"), notice.Key.Occurrence);
            var activityAt =
                notice.Key.Kind == LeaveNotificationKind.CoverageRequested
                && notice.Key.Occurrence > 1
                    ? coverageAssignedAt.GetValueOrDefault(key)
                    : recordedAt.GetValueOrDefault(key);
            notices[index] = notice with { ActivityAt = activityAt };
        }
    }
}
