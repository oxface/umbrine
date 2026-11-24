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
    bool HasUnmappedAbsence
);

public sealed record OwnReportingCoverage(
    DateOnly StartsOn,
    DateOnly EndsOn,
    ReportingCoverage Coverage
);

public sealed record PersonReportingCoverage(
    Guid PersonId,
    string PersonName,
    ReportingCoverage Coverage
);

public sealed record OrganizationReportingCoverage(
    DateOnly Today,
    DateOnly StartsOn,
    DateOnly EndsOn,
    PagedResult<PersonReportingCoverage> People
);

/// <summary>Reads all-project reporting coverage for one week or month in the current organization.</summary>
public interface ITimeReportingCoverage
{
    /// <summary>Reads the linked person's coverage, using the organization's business date by default.</summary>
    Task<OwnReportingCoverage> GetOwnAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        CancellationToken cancellationToken
    );

    /// <summary>Reads coverage totals for a page of active linked people as an authorized coordinator.</summary>
    Task<OrganizationReportingCoverage> ListPeopleAsync(
        ReportingCoveragePeriod period,
        DateOnly? anchorDate,
        PageRequest page,
        CancellationToken cancellationToken
    );
}
