namespace Umbrine.TimeReporting.Contracts;

public static class TimeReportingPermissions
{
    public const string ViewCoverage = "time-reporting.coverage.view";
    public const string ApproveAbsenceAdjustments = "time-reporting.absence-adjustments.approve";
    public const string CloseMonths = "time-reporting.months.close";
    public const string ManageSettings = "time-reporting.settings.manage";
}

public enum AbsenceReportingCategory
{
    PaidLeave = 1,
    UnpaidLeave = 2,
    Sickness = 3,
}

public sealed record TimeEntryAbsenceSource(
    Guid AbsenceId,
    AbsenceReportingCategory Category,
    bool IsPaid
);

public sealed record AbsenceReportingMapping(
    AbsenceReportingCategory Category,
    Guid ProjectId,
    Guid ArticleId
);

public sealed record PersonalReportingTarget(Guid PersonId, decimal WeeklyHours);

public sealed record ReportingTargetPerson(Guid Id, string Name);

public sealed record TimeReportingSettings(
    decimal DefaultWeeklyHours,
    IReadOnlyList<PersonalReportingTarget> PersonalTargets,
    IReadOnlyList<AbsenceReportingMapping> Mappings,
    long Version,
    ReportingDeadlines? Deadlines = null
);

public sealed record TimeReportingSettingsWorkspace(
    TimeReportingSettings Settings,
    IReadOnlyList<TimeReportingProject> InternalProjects,
    IReadOnlyList<ReportingTargetPerson> People,
    string TimeZoneId
);

public sealed record SaveTimeReportingSettings(
    decimal DefaultWeeklyHours,
    PersonalReportingTarget[] PersonalTargets,
    AbsenceReportingMapping[] Mappings,
    long ExpectedVersion,
    ReportingDeadlines? Deadlines = null
);

/// <summary>Maintains reporting targets, deadlines and absence mappings in the admitted organization.</summary>
public interface ITimeReportingSettings
{
    /// <summary>Returns the settings and eligible choices for an authorized maintainer.</summary>
    Task<TimeReportingSettingsWorkspace> GetAsync(CancellationToken cancellationToken);

    /// <summary>Evaluates draft cutoff rules against the organization's working calendar without saving.</summary>
    Task<ReportingDeadlinePreview> PreviewDeadlineAsync(
        PreviewReportingDeadline request,
        CancellationToken cancellationToken
    );

    /// <summary>Replaces the reporting settings at the expected version as an authorized maintainer.</summary>
    Task<TimeReportingSettings> SaveAsync(
        SaveTimeReportingSettings request,
        CancellationToken cancellationToken
    );
}

public sealed class TimeReportingSettingsConflictException : Exception;
