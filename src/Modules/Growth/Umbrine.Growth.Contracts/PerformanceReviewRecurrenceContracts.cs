using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

public sealed record CareerLevelReviewCadence(
    string CareerLevel,
    bool Enabled,
    int IntervalMonths,
    int PreparationLeadMonths
);

public sealed record ReviewCadenceAssignment(Guid Id, string ProfileName, string CareerLevel);

public sealed record ChooseReviewCadenceAssignment(Guid? AssignmentId, long ExpectedVersion);

public sealed record PerformanceReviewRecurrenceSettings(
    bool Enabled,
    int IntervalMonths,
    int PreparationLeadMonths,
    long Version,
    IReadOnlyList<CareerLevelReviewCadence> CareerLevels
);

public sealed record SavePerformanceReviewRecurrence(
    bool Enabled,
    int IntervalMonths,
    int PreparationLeadMonths,
    long ExpectedVersion,
    IReadOnlyList<CareerLevelReviewCadence>? CareerLevels = null
);

public sealed record SaveFirstPerformanceReviewTarget(DateOnly? TargetOn, long ExpectedVersion);

[JsonConverter(typeof(JsonStringEnumConverter<PerformanceReviewScheduleStatus>))]
public enum PerformanceReviewScheduleStatus
{
    Unscheduled = 1,
    Upcoming = 2,
    PreparationDue = 3,
    Overdue = 4,
    InPreparation = 5,
    InReview = 6,
}

public sealed record PerformanceReviewScheduleEntry(
    ReviewSubject Person,
    DateOnly? LastClosedOn,
    DateOnly? FirstTargetOn,
    long FirstTargetVersion,
    DateOnly? TargetOn,
    DateOnly? PrepareOn,
    PerformanceReviewScheduleStatus Status,
    Guid? ReviewId,
    bool CadenceEnabled,
    string? CareerLevel,
    IReadOnlyList<ReviewCadenceAssignment> CadenceAssignments,
    Guid? SelectedCadenceAssignmentId,
    long CadenceChoiceVersion,
    bool NeedsCadenceAssignment,
    DateOnly? PlannedMeetingOn
);

public sealed record ReviewPreparationInboxSummary(
    string PersonSlug,
    DateOnly TargetOn,
    bool IsOverdue,
    DateOnly? PrepareOn = null
);

/// <summary>Configures regular review timing and coordinates preparation for assigned employees.</summary>
public interface IPerformanceReviewRecurrence
{
    /// <summary>Reads timing for an authorized configurator or preparer.</summary>
    Task<PerformanceReviewRecurrenceSettings> SettingsAsync(CancellationToken cancellationToken);

    /// <summary>Changes the organization's timing with explicit configuration authority.</summary>
    Task<PerformanceReviewRecurrenceSettings> SaveSettingsAsync(
        SavePerformanceReviewRecurrence request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists current schedule entries for employees assigned to the caller.</summary>
    Task<PagedResult<PerformanceReviewScheduleEntry>> ListScheduleAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    /// <summary>Reads one assigned employee's current preparation dates and review state.</summary>
    Task<PerformanceReviewScheduleEntry> GetScheduleAsync(
        string personSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Chooses the current Personnel assignment that determines this employee's cadence.</summary>
    Task<PerformanceReviewScheduleEntry> ChooseCadenceAssignmentAsync(
        string personSlug,
        ChooseReviewCadenceAssignment request,
        CancellationToken cancellationToken
    );

    /// <summary>Sets or clears the initial target before the first approved closure.</summary>
    Task<PerformanceReviewScheduleEntry> SaveFirstTargetAsync(
        string personSlug,
        SaveFirstPerformanceReviewTarget request,
        CancellationToken cancellationToken
    );

    /// <summary>Opens existing preparation or creates one ordinary draft for a scheduled employee.</summary>
    Task<Guid> PrepareScheduledReviewAsync(string personSlug, CancellationToken cancellationToken);
}
