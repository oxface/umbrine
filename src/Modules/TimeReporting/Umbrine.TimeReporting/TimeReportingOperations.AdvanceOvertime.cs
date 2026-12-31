using Microsoft.EntityFrameworkCore;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

internal sealed partial class TimeReportingOperations
{
    public async Task<ReportedOvertimeRequest> RequestAdvanceOvertimeAsync(
        Guid requestId,
        RequestAdvanceOvertime request,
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

        if (request.WorkDate < await GetTodayAsync(cancellationToken))
            throw new TimeReportingValidationException(
                "time-reporting.overtime.planned-date-invalid"
            );

        var project = await projects.FindProjectForWorkDateAsync(
            person.Id,
            request.WorkDate,
            request.ProjectId,
            cancellationToken
        );
        if (project is null)
            throw new TimeReportingValidationException(
                "time-reporting.overtime.planned-project-ineligible"
            );

        await RequireOpenMonthAsync(
            person.Id,
            ReportingMonth.Containing(request.WorkDate).FirstDate,
            cancellationToken
        );
        await RequireAvailableOvertimeApproverAsync(project.Id, cancellationToken);

        // The person's reporting lock serializes this count with concurrent requests.
        var pending = await db.OvertimeRequests.CountAsync(
            item =>
                item.PersonId == person.Id
                && item.EntryId == null
                && item.Status == OvertimeStatus.Pending,
            cancellationToken
        );
        if (pending >= overtimeLimits.Value.MaxPendingAdvancePerPerson)
            throw new TimeReportingValidationException("time-reporting.overtime.too-many-pending");

        var week = ReportingDateRange.For(ReportingCoveragePeriod.Week, request.WorkDate);
        var overtime = OvertimeRequest.CreateAdvance(
            db.OrganizationId,
            requestId,
            person.Id,
            person.DisplayName,
            week.StartsOn,
            project.Id,
            project.Name,
            request.WorkDate,
            request.Hours,
            request.Description,
            CurrentActor()
        );
        await InsertOvertimeRequestAsync(overtime, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToOvertimeRequest(overtime);
    }
}
