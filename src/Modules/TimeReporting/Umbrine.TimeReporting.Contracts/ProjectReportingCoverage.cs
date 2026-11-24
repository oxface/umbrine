using Umbrine.Contracts;

namespace Umbrine.TimeReporting.Contracts;

public sealed record ReportingCoverageProject(Guid Id, string Name);

public sealed record ProjectReportingCoverage(
    IReadOnlyList<ReportingCoverageProject> Projects,
    Guid? ProjectId,
    DateOnly Today,
    DateOnly StartsOn,
    DateOnly EndsOn,
    ReportingDeadline? Deadline,
    ProjectReportingHours Totals,
    PagedResult<PersonProjectReportingCoverage> People
);

public sealed record PersonProjectReportingCoverage(
    Guid PersonId,
    string PersonName,
    ProjectReportingHours Hours
);

public sealed record ProjectReportingHours(
    decimal ApprovedHours,
    decimal AwaitingApprovalHours,
    decimal LateSubmittedHours
);
