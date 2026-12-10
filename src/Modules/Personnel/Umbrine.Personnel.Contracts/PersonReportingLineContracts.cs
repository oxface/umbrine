namespace Umbrine.Personnel.Contracts;

public sealed record ReportingPerson(Guid Id, string Slug, string DisplayName);

public sealed record PersonReportingLinePeriod(
    Guid Id,
    ReportingPerson Manager,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    DateTimeOffset? CancelledAt
);

public sealed record PersonReportingLineWorkspace(
    long Version,
    DateOnly Today,
    IReadOnlyList<PersonReportingLinePeriod> Periods,
    IReadOnlyList<ReportingPerson> EligibleManagers,
    IReadOnlyList<ReportingPerson> DirectReports
);

public sealed record UnitManagementEntry(ReportingPerson Person, ReportingPerson? Manager);

public sealed record UnitManagementWorkspace(
    DateOnly AsOf,
    IReadOnlyList<UnitManagementEntry> People
);

public sealed record RecordPersonReportingLine(
    Guid ManagerId,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    long ExpectedVersion
);

public sealed record EndPersonReportingLine(DateOnly EndsOn, long ExpectedVersion);

public sealed record CancelPersonReportingLine(long ExpectedVersion);

public sealed record PersonReportingLineChangedV1(
    PersonReportingLinePeriod? Before,
    PersonReportingLinePeriod After,
    PersonReportingLinePeriod? RelatedBefore,
    PersonReportingLinePeriod? RelatedAfter
) : PersonHistoryDetails;

/// <summary>Reads and maintains the dated direct-manager relationship for a Personnel record.</summary>
/// <remarks>Requires Personnel viewing authority; writes also require Assign direct managers.
/// Personnel serializes timeline changes by organization and commits them with their audit records.</remarks>
public interface IPersonReportingLines
{
    /// <summary>Reads the manager timeline and direct reports as of the organization's local business date.</summary>
    Task<PersonReportingLineWorkspace> GetAsync(
        string personSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Lists the people currently affiliated directly with a unit and their current managers.</summary>
    Task<UnitManagementWorkspace> GetUnitManagementAsync(
        Guid unitId,
        CancellationToken cancellationToken
    );

    /// <summary>Records a manager and closes a predecessor when the specified dates require a handover.</summary>
    Task<PersonReportingLineWorkspace> RecordAsync(
        string personSlug,
        RecordPersonReportingLine request,
        CancellationToken cancellationToken
    );

    /// <summary>Sets the inclusive last day of a current reporting line.</summary>
    Task<PersonReportingLineWorkspace> EndAsync(
        string personSlug,
        Guid periodId,
        EndPersonReportingLine request,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels an upcoming reporting line and restores a predecessor when the schedule allows it.</summary>
    Task<PersonReportingLineWorkspace> CancelAsync(
        string personSlug,
        Guid periodId,
        CancelPersonReportingLine request,
        CancellationToken cancellationToken
    );
}
