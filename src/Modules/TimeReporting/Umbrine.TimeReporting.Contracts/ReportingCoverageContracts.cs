using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.TimeReporting.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ReportingCoveragePeriod>))]
public enum ReportingCoveragePeriod
{
    Week = 1,
    Month = 2,
}

public sealed record ReportingCoverage(
    decimal ExpectedHours,
    decimal SubmittedWorkHours,
    decimal SubmittedProvisionalHours,
    decimal AcceptedAbsenceHours,
    decimal PendingLeaveHours,
    decimal UnreportedHours,
    bool HasUnmappedAbsence,
    ReportingDeadlineStatus? DeadlineStatus = null
);

public sealed record OwnReportingCoverage(
    DateOnly StartsOn,
    DateOnly EndsOn,
    ReportingCoverage Coverage,
    ReportingDeadline? Deadline = null
);

public sealed record PersonReportingCoverage(
    Guid PersonId,
    string PersonName,
    ReportingCoverage Coverage,
    ReportingMonthReadiness? Readiness = null,
    ReportingMonthClosing? Closing = null,
    bool CanCountPendingLeave = false
);

public sealed record OrganizationReportingCoverage(
    DateOnly Today,
    DateOnly StartsOn,
    DateOnly EndsOn,
    PagedResult<PersonReportingCoverage> People,
    ReportingDeadline? Deadline = null
);

/// <summary>Reads reporting coverage and project review oversight in the current organization.</summary>
public interface ITimeReportingCoverage
{
    /// <summary>Reads the linked person's coverage, using the organization's business date by default.</summary>
    Task<OwnReportingCoverage> GetOwnAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        CancellationToken cancellationToken
    );

    /// <summary>Reads coverage totals for linked people who are active or employed during the selected period.</summary>
    Task<OrganizationReportingCoverage> ListPeopleAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Reads participation and submitted hours for a project the caller is designated to review.</summary>
    /// <remarks>Defaults to the first reviewed project. An explicit out-of-scope project is not found.
    /// Project coverage contains no employee capacity, drafts, or Personnel absence data.</remarks>
    Task<ProjectReportingCoverage> GetProjectAsync(
        Guid? projectId,
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Reads review activity for the selected period across the caller's designated projects.</summary>
    Task<ProjectReviewOverview> ListMyProjectReviewsAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        ProjectReviewOverviewFilter status,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Reads review activity for the selected period across the organization with oversight authority.</summary>
    Task<ProjectReviewOverview> ListOrganizationProjectReviewsAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        ProjectReviewOverviewFilter status,
        Guid? reviewerPersonId,
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Lists outstanding submissions and projects without an available reviewer for an authorized coverage coordinator.</summary>
    /// <remarks>Reviews all pending reporting periods. The response includes aggregate counts and reviewer names.</remarks>
    Task<ProjectReviewOversight> ListProjectReviewExceptionsAsync(
        ProjectReviewIssue issue,
        PageRequest page,
        CancellationToken cancellationToken
    );
}
