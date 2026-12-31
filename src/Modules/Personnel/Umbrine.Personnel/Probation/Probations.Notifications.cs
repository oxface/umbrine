using System.Globalization;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Probation;

internal sealed partial class Probations
{
    private const string ExtendedAction = "probation.extended";
    private const string CancelledAction = "probation.cancelled";
    private const string DecidedAction = "probation.decided";

    /// <summary>Projects notices under the same live account link and HR responsibility as the case.</summary>
    internal async Task<(
        Guid UserId,
        IReadOnlyList<ProbationNotification> Items
    )> CurrentNotificationsAsync(CancellationToken cancellationToken, Guid? caseId = null)
    {
        var actor = await GetActorAsync(cancellationToken);
        var cases =
            from row in db.ProbationCases.AsNoTracking().IgnoreAutoIncludes()
            join person in RecordedPeople on row.PersonId equals person.Id
            where caseId == null || row.Id == caseId
            select new { Row = row, Person = person };

        var own = await cases
            .Where(item => item.Person.LinkedUserId == actor.Id)
            .Select(item => new { item.Row.Id, item.Person.RecordedProfile!.DisplayName })
            .ToDictionaryAsync(
                item => item.Id.ToString("D"),
                item => item.DisplayName,
                cancellationToken
            );

        var notices = new List<ProbationNotification>();
        if (own.Count > 0)
            notices.AddRange(await ListEmployeeNoticesAsync(own, cancellationToken));

        var canDecide = actor.Has(ProbationPermissions.Decide);
        if (!canDecide && !actor.Has(ProbationPermissions.Prepare))
            return (actor.Id, notices);

        var ownRecords = PeopleQueries.SubjectPersonIds(db, actor.Id);
        var assigned = await cases
            .Where(item =>
                item.Row.State == ProbationState.Active
                && item.Person.ResponsibleHrUserIds.Contains(actor.Id)
                && !ownRecords.Contains(item.Person.Id)
            )
            .Select(item => new { item.Row, item.Person.RecordedProfile!.DisplayName })
            .ToArrayAsync(cancellationToken);
        if (assigned.Length == 0)
            return (actor.Id, notices);

        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(calendar.TimeZoneId);
        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime
        );
        var approaching =
            new List<(ProbationCaseRow Row, string DisplayName, DateOnly PrepareOn)>();
        foreach (var item in assigned)
        {
            var row = item.Row;
            var prepareOn = row.EndOn.AddDays(-row.Plan.PreparationLeadDays);
            if (!canDecide && prepareOn > today)
                continue;

            var (_, state, closedAt) = await FindSupportingReviewAsync(row, cancellationToken);
            if (state == PerformanceReviewState.Closed)
            {
                if (canDecide)
                    notices.Add(
                        new(
                            new(ProbationNotificationKind.DecisionReady, row.Id, 1),
                            item.DisplayName,
                            row.EndOn,
                            closedAt
                        )
                    );

                continue;
            }

            if (prepareOn <= today)
                approaching.Add((row, item.DisplayName, prepareOn));
        }

        if (approaching.Count > 0)
            notices.AddRange(
                await ToEndApproachingNoticesAsync(actor.Id, approaching, zone, cancellationToken)
            );

        return (actor.Id, notices);
    }

    /// <summary>
    /// Dates each follow-up reminder by when it became the HR member's work: the later of the start
    /// of its preparation date, the case's latest date-setting change and the HR assignment.
    /// </summary>
    private async Task<ProbationNotification[]> ToEndApproachingNoticesAsync(
        Guid userId,
        IReadOnlyList<(ProbationCaseRow Row, string DisplayName, DateOnly PrepareOn)> approaching,
        TimeZoneInfo zone,
        CancellationToken cancellationToken
    )
    {
        var assignedAt = await responsibilities.ListResponsibilityAssignedAtAsync(
            userId,
            approaching.Select(item => item.Row.PersonId).Distinct().ToArray(),
            cancellationToken
        );
        var keys = approaching.Select(item => item.Row.Id.ToString("D")).ToArray();
        // Application, setup revision and extension set the end date and preparation lead.
        var scheduledAt = (
            await db.Set<AuditRecord>()
                .AsNoTracking()
                .Where(entry =>
                    entry.SubjectType == "probation-case"
                    && keys.Contains(entry.SubjectKey)
                    && (
                        entry.Action == "probation.applied"
                        || entry.Action == "probation.setup-revised"
                        || entry.Action == ExtendedAction
                    )
                )
                .Select(entry => new { entry.SubjectKey, entry.OccurredAt })
                .ToArrayAsync(cancellationToken)
        )
            .GroupBy(entry => Guid.Parse(entry.SubjectKey!))
            .ToDictionary(group => group.Key, group => group.Max(entry => entry.OccurredAt));

        // A missing record yields DateTimeOffset.MinValue, which never moves the date.
        return approaching
            .Select(item =>
            {
                var firstDay = item.PrepareOn.ToDateTime(TimeOnly.MinValue);
                var preparationDue = new DateTimeOffset(firstDay, zone.GetUtcOffset(firstDay));
                var actionableAt = new[]
                {
                    preparationDue,
                    scheduledAt.GetValueOrDefault(item.Row.Id),
                    assignedAt.GetValueOrDefault(item.Row.PersonId),
                }.Max();
                return new ProbationNotification(
                    new(
                        ProbationNotificationKind.EndApproaching,
                        item.Row.Id,
                        item.Row.EndOn.DayNumber
                    ),
                    item.DisplayName,
                    item.Row.EndOn,
                    actionableAt
                );
            })
            .ToArray();
    }

    private async Task<ProbationNotification[]> ListEmployeeNoticesAsync(
        Dictionary<string, string> cases,
        CancellationToken cancellationToken
    )
    {
        var keys = cases.Keys.ToArray();
        var rows = await db.Set<AuditRecord>()
            .AsNoTracking()
            .Where(item =>
                item.SubjectType == "probation-case"
                && keys.Contains(item.SubjectKey)
                && (
                    item.Action == ExtendedAction
                    || item.Action == CancelledAction
                    || item.Action == DecidedAction
                )
                && item.Details.GetProperty(nameof(HistoryData.NotifyEmployee)).GetBoolean()
            )
            .Select(item => new
            {
                CaseId = item.SubjectKey!,
                item.Action,
                item.OccurredAt,
                Version = item.Details.GetProperty(nameof(HistoryData.Version)).GetInt64(),
                EndOn = item.Details.GetProperty(nameof(HistoryData.EndOn)).GetString(),
            })
            .ToArrayAsync(cancellationToken);

        return rows.Select(item => new ProbationNotification(
                new(
                    item.Action switch
                    {
                        ExtendedAction => ProbationNotificationKind.Extended,
                        CancelledAction => ProbationNotificationKind.Cancelled,
                        DecidedAction => ProbationNotificationKind.DecisionRecorded,
                        _ => throw new InvalidOperationException(
                            "Unexpected probation notice action."
                        ),
                    },
                    Guid.Parse(item.CaseId),
                    item.Version
                ),
                cases[item.CaseId],
                item.EndOn is { } date
                    ? DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : null,
                item.OccurredAt
            ))
            .ToArray();
    }
}
