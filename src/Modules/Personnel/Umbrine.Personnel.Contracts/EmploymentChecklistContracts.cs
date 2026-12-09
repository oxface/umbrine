using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ChecklistPurpose>))]
public enum ChecklistPurpose
{
    Onboarding = 1,
    Offboarding = 2,
}

public static class OnboardingPermissions
{
    public const string Manage = "personnel.onboarding.manage";
    public const string MaintainPresets = "personnel.onboarding.maintain-presets";
}

[JsonConverter(typeof(JsonStringEnumConverter<ChecklistState>))]
public enum ChecklistState
{
    Draft = 1,
    Active = 2,
    Closed = 3,
    Cancelled = 4,
}

[JsonConverter(typeof(JsonStringEnumConverter<ChecklistActivityKind>))]
public enum ChecklistActivityKind
{
    External = 1,
    DirectManager = 2,
}

public sealed record ChecklistPresetActivity(
    string Title,
    int WorkingDayOffset,
    ChecklistActivityKind Kind
);

public sealed record ChecklistPreset(
    Guid Id,
    long Version,
    string Name,
    IReadOnlyList<ChecklistPresetActivity> Activities,
    DepartureReason? DepartureReason = null
);

public sealed record SaveChecklistPreset(
    string Name,
    IReadOnlyList<ChecklistPresetActivity> Activities,
    long ExpectedVersion,
    DepartureReason? DepartureReason = null
);

public sealed record CreateChecklistDraft(
    Guid EmploymentPeriodId,
    Guid PresetId,
    long PresetVersion
);

public sealed record ChecklistActivityInput(
    Guid? Id,
    string Title,
    ChecklistActivityKind Kind,
    Guid? AssigneeId,
    DateOnly DueOn
);

public sealed record ReviseChecklistDraft(
    long ExpectedVersion,
    IReadOnlyList<ChecklistActivityInput> Activities
);

public sealed record ChangeChecklistAnchor(long ExpectedVersion, DateOnly Date);

public sealed record AdjustChecklistDeadline(long ExpectedVersion, Guid ActivityId, DateOnly DueOn);

public sealed record ChecklistDeadlineChange(
    Guid ActivityId,
    string Title,
    DateOnly Before,
    DateOnly After
);

/// <summary>Names the unfinished activity, active replacement assignee and expected checklist version.</summary>
public sealed record ReassignChecklistActivity(
    Guid ActivityId,
    Guid AssigneeId,
    long ExpectedVersion
);

public sealed record ChangeChecklistState(long ExpectedVersion);

public sealed record CancelChecklist(long ExpectedVersion, string Reason);

public sealed record ChecklistActivity(
    Guid Id,
    string Title,
    ChecklistActivityKind Kind,
    Guid? AssigneeId,
    DateOnly DueOn,
    DateTimeOffset? CompletedAt,
    DateOnly? ProposedDueOn
);

public sealed record ChecklistHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    string? Activity,
    string? Note,
    DateOnly? PreviousDate,
    DateOnly? NewDate,
    IReadOnlyList<ChecklistDeadlineChange>? DeadlineChanges,
    DateTimeOffset? SuspensionAt,
    IReadOnlyList<ChecklistActivity>? ActivitiesBefore,
    IReadOnlyList<ChecklistActivity>? ActivitiesAfter
);

public sealed record ChecklistCase(
    Guid Id,
    long Version,
    ChecklistState State,
    DateOnly AnchorOn,
    string PresetName,
    IReadOnlyList<ChecklistActivity> Activities,
    IReadOnlyList<ChecklistHistoryEntry> History,
    DateTimeOffset? AccessCutoffToReview
);

public sealed record ChecklistMember(Guid UserId, string Name);

public sealed record ChecklistMembershipAccess(
    bool IsActive,
    DateTimeOffset? SuspensionAt,
    string TimeZoneId
);

/// <summary>An active probation case that still starts on a date before the employment's joining date changed.</summary>
public sealed record ChecklistProbationWarning(Guid CaseId, DateOnly CaseStartOn);

public sealed record ChecklistWorkspace(
    PersonEmploymentPeriod? Employment,
    DateOnly? AnchorOn,
    ChecklistCase? Case,
    IReadOnlyList<ChecklistPreset> Presets,
    IReadOnlyList<ChecklistMember> Members,
    ChecklistMembershipAccess? MembershipAccess,
    OffboardingHandover? Handover,
    ChecklistProbationWarning? ProbationWarning
);

public sealed record ChecklistInboxItem(
    Guid ActivityId,
    string PersonSlug,
    string PersonName,
    string Title,
    DateOnly DueOn,
    ChecklistActivityKind Kind
);

/// <summary>Maintains reusable presets and employment-specific checklists.</summary>
public interface IEmploymentChecklists
{
    /// <summary>Lists organization presets for authorized maintainers.</summary>
    Task<IReadOnlyList<ChecklistPreset>> ListPresetsAsync(CancellationToken cancellationToken);

    /// <summary>Creates an organization preset.</summary>
    Task<ChecklistPreset> CreatePresetAsync(
        SaveChecklistPreset request,
        CancellationToken cancellationToken
    );

    /// <summary>Revises a preset for subsequent drafts.</summary>
    Task<ChecklistPreset> RevisePresetAsync(
        Guid id,
        SaveChecklistPreset request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads a checklist for a person under their assigned HR authority.</summary>
    Task<ChecklistWorkspace> GetAsync(
        string personSlug,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Copies a reviewed preset into a draft for the confirmed employment period.</summary>
    Task<ChecklistWorkspace> CreateDraftAsync(
        string personSlug,
        CreateChecklistDraft request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Revises activities before the checklist starts.</summary>
    Task<ChecklistWorkspace> ReviseDraftAsync(
        string personSlug,
        ReviseChecklistDraft request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Changes the employment date of an active checklist and records a deadline proposal.</summary>
    Task<ChecklistWorkspace> ChangeAnchorAsync(
        string personSlug,
        ChangeChecklistAnchor request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Applies the reviewed proposal to eligible activities at the displayed checklist version.</summary>
    Task<ChecklistWorkspace> ApplyProposedDeadlinesAsync(
        string personSlug,
        ChangeChecklistState request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Sets an explicit override for an unfinished activity in an active checklist.</summary>
    Task<ChecklistWorkspace> AdjustDeadlineAsync(
        string personSlug,
        AdjustChecklistDeadline request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Reassigns an unfinished activity in an active checklist to a different active member.</summary>
    /// <remarks>
    /// Requires the checklist's manage permission and current responsible HR assignment for the person;
    /// the checklist subject cannot act as coordinator. The change advances the expected checklist version
    /// and records an attributable, dated history entry with the previous and new assignments.
    /// </remarks>
    Task<ChecklistWorkspace> ReassignActivityAsync(
        string personSlug,
        ReassignChecklistActivity request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Starts the finished draft and makes its pending activities available to assignees.</summary>
    Task<ChecklistWorkspace> StartAsync(
        string personSlug,
        ChangeChecklistState request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Confirms that all activities are complete and closes the case.</summary>
    Task<ChecklistWorkspace> CloseAsync(
        string personSlug,
        ChangeChecklistState request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );

    /// <summary>Cancels an unfinished checklist while preserving recorded work.</summary>
    Task<ChecklistWorkspace> CancelAsync(
        string personSlug,
        CancelChecklist request,
        CancellationToken cancellationToken,
        Guid? periodId = null
    );
}

/// <summary>Provides the signed-in assignee's pending employment checklist activities.</summary>
public interface IEmploymentChecklistInbox
{
    /// <summary>Lists pending activities for the admitted assignee.</summary>
    Task<IReadOnlyList<ChecklistInboxItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Reads an exact pending activity under the current assignee's authority.</summary>
    Task<ChecklistInboxItem> GetPendingAsync(Guid activityId, CancellationToken cancellationToken);

    /// <summary>Records the named assignee's explicit confirmation of external work.</summary>
    Task ConfirmExternalAsync(Guid activityId, CancellationToken cancellationToken);
}

/// <summary>Coordinates confirmed-hire checklists.</summary>
public interface IOnboarding : IEmploymentChecklists;

/// <summary>Coordinates departure checklists for ended employment periods.</summary>
public interface IOffboarding : IEmploymentChecklists;

/// <summary>Provides pending onboarding activities to their assignees.</summary>
public interface IOnboardingInbox : IEmploymentChecklistInbox;

/// <summary>Provides pending offboarding activities to their assignees.</summary>
public interface IOffboardingInbox : IEmploymentChecklistInbox;

public sealed class ChecklistNotFoundException() : Exception("Checklist record unavailable.");
