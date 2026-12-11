using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<OvertimeWeek> GetMyOvertimeWeekAsync(
        DateOnly anchorDate,
        CancellationToken cancellationToken
    )
    {
        var person = await GetLinkedPersonAsync(cancellationToken);
        return await ReadOvertimeWeekAsync(person, anchorDate, cancellationToken);
    }

    public async Task<ReportedOvertimeRequest> RequestActualOvertimeAsync(
        Guid requestId,
        RequestActualOvertime request,
        CancellationToken cancellationToken
    )
    {
        var person = await GetLinkedPersonAsync(cancellationToken);
        if (requestId == Guid.Empty)
            throw new TimeReportingValidationException("time-reporting.overtime.request-invalid");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockPersonReportingAsync(person.Id, cancellationToken);
        var previous = await FindOwnOvertimeRequestAsync(person.Id, requestId, cancellationToken);
        if (previous is not null)
            return previous.Matches(request)
                ? ToOvertimeRequest(previous)
                : throw new OvertimeConflictException();

        var entry = await ReviewableEntries()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == request.EntryId && item.PersonId == person.Id,
                cancellationToken
            )
            ?? throw new TimeEntryNotFoundException();
        entry.EnsureVersion(request.ExpectedEntryVersion);
        await RequireOpenMonthAsync(person.Id, entry.MonthStart, cancellationToken);

        var week = await ReadOvertimeWeekAsync(person, entry.Details.WorkDate, cancellationToken);
        var candidate = week.Candidates.SingleOrDefault(item => item.EntryId == entry.Id);
        if (candidate is null)
            throw new TimeReportingValidationException("time-reporting.overtime.entry-ineligible");

        var attribution = entry.Details.Attribution;
        if (request.AdvanceRequestId is null)
            await RequireAvailableOvertimeApproverAsync(attribution.ProjectId, cancellationToken);

        var overtime = OvertimeRequest.CreateActual(
            db.OrganizationId,
            requestId,
            person.Id,
            person.DisplayName,
            entry.Id,
            week.StartsOn,
            new(
                attribution.ProjectId,
                attribution.ProjectName,
                attribution.ArticleName,
                entry.Details.WorkDate,
                entry.Details.Hours
            ),
            request.Hours,
            candidate.AvailableHours,
            request.Description,
            CurrentActor()
        );
        if (request.AdvanceRequestId is { } advanceId)
        {
            var available = candidate.AdvanceApprovals.SingleOrDefault(item =>
                item.RequestId == advanceId
            );
            if (available is null)
                throw new TimeReportingValidationException(
                    "time-reporting.overtime.advance-ineligible"
                );

            var approval = await FindOwnOvertimeRequestAsync(
                person.Id,
                advanceId,
                cancellationToken
            )
                ?? throw new TimeReportingValidationException(
                    "time-reporting.overtime.advance-ineligible"
                );
            overtime.ApplyAdvanceApproval(approval, approval.Hours - available.AvailableHours);
        }

        await InsertOvertimeRequestAsync(overtime, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToOvertimeRequest(overtime);
    }

    private Task<OvertimeRequest?> FindOwnOvertimeRequestAsync(
        Guid personId,
        Guid requestId,
        CancellationToken cancellationToken
    ) =>
        db
            .OvertimeRequests.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == requestId && item.PersonId == personId,
                cancellationToken
            );

    private async Task InsertOvertimeRequestAsync(
        OvertimeRequest request,
        CancellationToken cancellationToken
    )
    {
        db.OvertimeRequests.Add(request);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_overtime_requests",
                    }
            )
        {
            throw new OvertimeConflictException();
        }
    }

    public async Task<IReadOnlyList<ReportedOvertimeRequest>> ListOvertimeApprovalsAsync(
        DateOnly month,
        CancellationToken cancellationToken
    )
    {
        var range = ReportingDateRange.For(
            ReportingCoveragePeriod.Month,
            ReadMonth(month).FirstDate
        );
        var person = await GetLinkedPersonAsync(cancellationToken);
        var projectIds = await projects.ListOvertimeProjectIdsAsync(person.Id, cancellationToken);
        if (projectIds.Count == 0)
            return [];

        var requests = await db
            .OvertimeRequests.AsNoTracking()
            .Where(request =>
                request.PersonId != person.Id
                && projectIds.Contains(request.Work.ProjectId)
                && (
                    request.AdjustmentMonth == range.StartsOn
                    || (
                        request.AdjustmentMonth == null
                        && request.Work.WorkDate >= range.StartsOn
                        && request.Work.WorkDate <= range.EndsOn
                    )
                )
            )
            .OrderBy(request =>
                request.Status != OvertimeStatus.Pending || request.VoidedAt != null
            )
            .ThenBy(request => request.RequestedAt)
            .ThenBy(request => request.Id)
            .ToArrayAsync(cancellationToken);

        return requests.Select(ToOvertimeRequest).ToArray();
    }

    public async Task<ReportedOvertimeRequest> DecideOvertimeAsync(
        Guid requestId,
        DecideOvertime request,
        CancellationToken cancellationToken
    )
    {
        var approver = await GetLinkedPersonAsync(cancellationToken);
        var overtime = await db.OvertimeRequests.SingleOrDefaultAsync(
            item => item.Id == requestId,
            cancellationToken
        ) ?? throw new OvertimeNotFoundException();
        if (
            overtime.PersonId == approver.Id
            || await projects.FindOvertimeApproverAsync(overtime.Work.ProjectId, cancellationToken)
                != approver.Id
        )
            throw new OvertimeNotFoundException();

        overtime.Decide(request, CurrentActor());
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new OvertimeConflictException();
        }

        return ToOvertimeRequest(overtime);
    }

    private async Task<OvertimeWeek> ReadOvertimeWeekAsync(
        PersonnelDirectoryEntry person,
        DateOnly date,
        CancellationToken cancellationToken,
        Guid? confirmingOriginalEntryId = null
    )
    {
        var week = await ReadCoveragePeriodAsync(
            ReportingCoveragePeriod.Week,
            date,
            cancellationToken
        );
        var range = week.Range;
        var calendars = await ReadWorkingHoursAsync(
            week.Calendar,
            week.Settings.Policy,
            [person.Id],
            cancellationToken
        );
        var workingHours = calendars[person.Id];
        var expected = workingHours.In(range);
        var absence = await absenceReporting.AcceptedActualHoursAsync(
            person.Id,
            range,
            week.Today,
            workingHours,
            cancellationToken
        );
        var actual = await ReviewableEntries()
            .AsNoTracking()
            .Where(entry =>
                entry.PersonId == person.Id
                && entry.Details.WorkDate >= range.StartsOn
                && entry.Details.WorkDate <= range.EndsOn
                && entry.Details.WorkDate <= week.Today
                && (
                    entry.Details.OriginalEntryId != null
                        ? entry.Status == WorkEntryStatus.Approved
                        : (
                            !entry.Details.IsProvisional
                            || entry.ConfirmedAt != null
                            || entry.Id == confirmingOriginalEntryId
                            || db.Entries.Any(adjustment =>
                                adjustment.Details.OriginalEntryId == entry.Id
                                && adjustment.ReallocationId == null
                                && adjustment.Status == WorkEntryStatus.Approved
                            )
                        )
                )
            )
            .OrderBy(entry => entry.Details.WorkDate)
            .ThenBy(entry => entry.Id)
            .ToArrayAsync(cancellationToken);
        var requests = await db
            .OvertimeRequests.AsNoTracking()
            .Where(item => item.PersonId == person.Id && item.WeekStart == range.StartsOn)
            .OrderBy(item => item.RequestedAt)
            .ThenBy(item => item.Id)
            .ToArrayAsync(cancellationToken);
        var awaitingReassignment = await ReadAwaitingApproverReassignmentAsync(
            requests,
            cancellationToken
        );

        var actualHours = actual.Sum(entry => entry.Details.Hours);
        var excess = Math.Max(0, actualHours - Math.Max(0, expected - absence));
        var actualRequests = requests
            .Where(request => request.EntryId.HasValue && request.VoidedAt is null)
            .ToArray();
        var unrequested = Math.Max(0, excess - actualRequests.Sum(request => request.Hours));
        var byEntry = actualRequests
            .GroupBy(request => request.EntryId!.Value)
            .ToDictionary(group => group.Key, group => group.Sum(request => request.Hours));
        var approvalsByWork = requests
            .Where(request => request.IsApprovedAdvance)
            .ToLookup(request => (request.Work.ProjectId, request.Work.WorkDate));
        var approvalIds = requests
            .Where(request => request.IsApprovedAdvance)
            .Select(request => request.Id)
            .ToArray();
        // Applied work can follow a date change into another week, so count every live use.
        var appliedByPlan = await db
            .OvertimeRequests.AsNoTracking()
            .Where(request =>
                request.PersonId == person.Id
                && request.AdvanceRequestId != null
                && approvalIds.Contains(request.AdvanceRequestId.Value)
                && request.VoidedAt == null
            )
            .GroupBy(request => request.AdvanceRequestId!.Value)
            .Select(group => new { group.Key, Hours = group.Sum(request => request.Hours) })
            .ToDictionaryAsync(group => group.Key, group => group.Hours, cancellationToken);
        var closedMonths = await db
            .MonthClosures.AsNoTracking()
            .Where(row =>
                row.PersonId == person.Id
                && row.MonthStart >= ReportingMonth.Containing(range.StartsOn).FirstDate
                && row.MonthStart <= ReportingMonth.Containing(range.EndsOn).FirstDate
            )
            .Select(row => row.MonthStart)
            .ToArrayAsync(cancellationToken);
        var candidates = actual
            .Where(entry =>
                entry.Details.OriginalEntryId == null && !closedMonths.Contains(entry.MonthStart)
            )
            .Select(entry => new ActualOvertimeCandidate(
                entry.Id,
                entry.Version,
                entry.Details.WorkDate,
                entry.Details.Attribution.ProjectName,
                entry.Details.Attribution.ArticleName,
                Math.Min(unrequested, entry.Details.Hours - byEntry.GetValueOrDefault(entry.Id)),
                approvalsByWork[(entry.Details.Attribution.ProjectId, entry.Details.WorkDate)]
                    .Select(approval => new AvailableAdvanceOvertime(
                        approval.Id,
                        approval.Hours - appliedByPlan.GetValueOrDefault(approval.Id),
                        approval.RequestedAt,
                        approval.Description
                    ))
                    .Where(approval => approval.AvailableHours > 0)
                    .ToArray()
            ))
            .Where(candidate => candidate.AvailableHours > 0)
            .ToArray();

        return new(
            range.StartsOn,
            range.EndsOn,
            expected,
            absence,
            actualHours,
            excess,
            unrequested,
            candidates,
            requests
                .Select(request =>
                    ToOvertimeRequest(request) with
                    {
                        AwaitsApproverReassignment = awaitingReassignment.ContainsKey(request.Id),
                    }
                )
                .ToArray()
        );
    }

    /// <summary>Finds pending requests that no other eligible overtime approver can decide.</summary>
    /// <remarks>An approver cannot decide their own request, and a project whose designated
    /// approver has left or been suspended has nobody eligible. Either way a project catalogue
    /// manager must designate another approver first. The value is the current eligible
    /// designation, or null when the project has none.</remarks>
    private async Task<
        Dictionary<Guid, OvertimeApproverDesignation?>
    > ReadAwaitingApproverReassignmentAsync(
        IEnumerable<OvertimeRequest> requests,
        CancellationToken cancellationToken
    )
    {
        var pending = requests
            .Where(request => request.Status == OvertimeStatus.Pending && request.VoidedAt is null)
            .ToArray();
        var designations = await projects.ListOvertimeApproverDesignationsAsync(
            pending.Select(request => request.Work.ProjectId).Distinct().ToArray(),
            cancellationToken
        );
        var conflicts = new Dictionary<Guid, OvertimeApproverDesignation?>();
        foreach (var request in pending)
        {
            designations.TryGetValue(request.Work.ProjectId, out var designation);
            if (designation is null || request.PersonId == designation.PersonId)
                conflicts.Add(request.Id, designation);
        }

        return conflicts;
    }

    private async Task RequestAdjustmentOvertimeAsync(
        TimeEntryRecord adjustment,
        ReportingActor actor,
        CancellationToken cancellationToken
    )
    {
        if (adjustment.Details.Hours <= 0)
            return;

        var person = (await personnel.ListAsync(cancellationToken)).SingleOrDefault(candidate =>
            candidate.Id == adjustment.PersonId
        ) ?? throw new ReportingPersonNotFoundException();
        var details = adjustment.Details;
        var week = await ReadOvertimeWeekAsync(
            person,
            details.WorkDate,
            cancellationToken,
            details.OriginalEntryId
        );
        var allowance = Math.Max(0, week.ExpectedHours - week.AcceptedAbsenceHours);
        var overtime =
            Math.Max(0, week.ActualWorkedHours + details.Hours - allowance) - week.ExcessHours;
        if (overtime == 0)
            return;

        var attribution = details.Attribution;
        await RequireAvailableOvertimeApproverAsync(attribution.ProjectId, cancellationToken);
        db.OvertimeRequests.Add(
            OvertimeRequest.CreateActual(
                db.OrganizationId,
                Guid.CreateVersion7(),
                adjustment.PersonId,
                adjustment.PersonName,
                adjustment.Id,
                week.StartsOn,
                new(
                    attribution.ProjectId,
                    attribution.ProjectName,
                    attribution.ArticleName,
                    details.WorkDate,
                    details.Hours
                ),
                overtime,
                overtime,
                details.CorrectionReason,
                actor,
                adjustment.MonthStart
            )
        );
    }

    /// <summary>Keeps live reported-work requests bound to the work being submitted.</summary>
    /// <remarks>Runs under the reporter's held reporting lock; the caller saves. Only returned
    /// work that is submitted again can already carry requests, and only its submitted details
    /// count, so private draft changes in between have no effect.</remarks>
    private async Task ReconcileOvertimeWithResubmittedWorkAsync(
        IReadOnlyCollection<TimeEntryRecord> submitted,
        ReportingActor reporter,
        CancellationToken cancellationToken
    )
    {
        var rows = submitted.ToDictionary(row => row.Id);
        var ids = rows.Keys.ToArray();
        var requests = await db
            .OvertimeRequests.Where(request =>
                request.EntryId != null
                && ids.Contains(request.EntryId.Value)
                && request.AdjustmentMonth == null
                && request.VoidedAt == null
            )
            .ToArrayAsync(cancellationToken);

        foreach (var request in requests)
        {
            var details = rows[request.EntryId!.Value].Details;
            var attribution = details.Attribution;
            request.ReconcileWithResubmittedWork(
                new(
                    attribution.ProjectId,
                    attribution.ProjectName,
                    attribution.ArticleName,
                    details.WorkDate,
                    details.Hours
                ),
                ReportingDateRange.For(ReportingCoveragePeriod.Week, details.WorkDate).StartsOn,
                reporter
            );
        }
    }

    private async Task RequireAvailableOvertimeApproverAsync(
        Guid projectId,
        CancellationToken cancellationToken
    )
    {
        var approver = await projects.FindOvertimeApproverAsync(projectId, cancellationToken);
        if (
            approver is null
            || !(await personnel.ListAsync(cancellationToken)).Any(candidate =>
                candidate.Id == approver && candidate.UserId.HasValue && candidate.IsAvailable
            )
        )
            throw new TimeReportingValidationException("time-reporting.overtime.approver-required");
    }

    private static ReportedOvertimeRequest ToOvertimeRequest(OvertimeRequest request) =>
        new(
            request.Id,
            request.EntryId,
            request.PersonName,
            request.Work.ProjectName,
            request.Work.ArticleName,
            request.WeekStart,
            request.Work.WorkDate,
            request.Work.EntryHours,
            request.Hours,
            request.Description,
            request.Status,
            request.RequestedAt,
            request.DecidedAt,
            request.DecisionReason,
            request.Version,
            request.AdjustmentMonth,
            request.AdvanceRequestId,
            VoidedAt: request.VoidedAt
        );
}
