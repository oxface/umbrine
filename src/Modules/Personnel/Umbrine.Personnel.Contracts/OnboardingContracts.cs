using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

public static class OnboardingPermissions
{
    public const string Manage = "personnel.onboarding.manage";
    public const string MaintainPresets = "personnel.onboarding.maintain-presets";
}

[JsonConverter(typeof(JsonStringEnumConverter<OnboardingState>))]
public enum OnboardingState
{
    Draft = 1,
    Active = 2,
    Closed = 3,
    Cancelled = 4,
}

[JsonConverter(typeof(JsonStringEnumConverter<OnboardingActivityKind>))]
public enum OnboardingActivityKind
{
    External = 1,
    DirectManager = 2,
}

public sealed record OnboardingPresetActivity(
    string Title,
    int WorkingDayOffset,
    OnboardingActivityKind Kind
);

public sealed record OnboardingPreset(
    Guid Id,
    long Version,
    string Name,
    IReadOnlyList<OnboardingPresetActivity> Activities
);

public sealed record SaveOnboardingPreset(
    string Name,
    IReadOnlyList<OnboardingPresetActivity> Activities,
    long ExpectedVersion
);

public sealed record CreateOnboardingDraft(
    Guid EmploymentPeriodId,
    Guid PresetId,
    long PresetVersion
);

public sealed record OnboardingActivityInput(
    Guid? Id,
    string Title,
    OnboardingActivityKind Kind,
    Guid? AssigneeId,
    DateOnly DueOn
);

public sealed record ReviseOnboardingDraft(
    long ExpectedVersion,
    IReadOnlyList<OnboardingActivityInput> Activities
);

public sealed record ChangeOnboardingState(long ExpectedVersion);

public sealed record CancelOnboarding(long ExpectedVersion, string Reason);

public sealed record OnboardingActivity(
    Guid Id,
    string Title,
    OnboardingActivityKind Kind,
    Guid? AssigneeId,
    DateOnly DueOn,
    DateTimeOffset? CompletedAt
);

public sealed record OnboardingHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorId,
    string Action,
    int SchemaVersion,
    string? Activity,
    string? Note
);

public sealed record OnboardingCase(
    Guid Id,
    long Version,
    OnboardingState State,
    DateOnly JoiningOn,
    string PresetName,
    IReadOnlyList<OnboardingActivity> Activities,
    IReadOnlyList<OnboardingHistoryEntry> History
);

public sealed record OnboardingMember(Guid UserId, string Name);

public sealed record OnboardingWorkspace(
    EmploymentPeriod? Employment,
    OnboardingCase? Case,
    IReadOnlyList<OnboardingPreset> Presets,
    IReadOnlyList<OnboardingMember> Members
);

public sealed record OnboardingInboxItem(
    Guid ActivityId,
    string PersonSlug,
    string PersonName,
    string Title,
    DateOnly DueOn,
    OnboardingActivityKind Kind
);

/// <summary>Maintains reusable onboarding presets and employment-specific checklists.</summary>
public interface IOnboarding
{
    /// <summary>Lists organization presets for authorized maintainers.</summary>
    Task<IReadOnlyList<OnboardingPreset>> ListPresetsAsync(CancellationToken cancellationToken);

    /// <summary>Creates an organization preset.</summary>
    Task<OnboardingPreset> CreatePresetAsync(
        SaveOnboardingPreset request,
        CancellationToken cancellationToken
    );

    /// <summary>Revises a preset for subsequent drafts.</summary>
    Task<OnboardingPreset> RevisePresetAsync(
        Guid id,
        SaveOnboardingPreset request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads onboarding for a person under their assigned HR authority.</summary>
    Task<OnboardingWorkspace> GetAsync(string personSlug, CancellationToken cancellationToken);

    /// <summary>Copies a reviewed preset into a draft for the confirmed employment period.</summary>
    Task<OnboardingWorkspace> CreateDraftAsync(
        string personSlug,
        CreateOnboardingDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Revises activities before the checklist starts.</summary>
    Task<OnboardingWorkspace> ReviseDraftAsync(
        string personSlug,
        ReviseOnboardingDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Starts the finished draft and makes its pending activities available to assignees.</summary>
    Task<OnboardingWorkspace> StartAsync(
        string personSlug,
        ChangeOnboardingState request,
        CancellationToken cancellationToken
    );

    /// <summary>Confirms that all activities are complete and closes the case.</summary>
    Task<OnboardingWorkspace> CloseAsync(
        string personSlug,
        ChangeOnboardingState request,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels unfinished onboarding while preserving recorded work.</summary>
    Task<OnboardingWorkspace> CancelAsync(
        string personSlug,
        CancelOnboarding request,
        CancellationToken cancellationToken
    );
}

/// <summary>Provides the signed-in assignee's pending onboarding activities.</summary>
public interface IOnboardingInbox
{
    /// <summary>Lists pending activities for the admitted assignee.</summary>
    Task<IReadOnlyList<OnboardingInboxItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Records the named assignee's explicit confirmation of external work.</summary>
    Task ConfirmExternalAsync(Guid activityId, CancellationToken cancellationToken);
}

public sealed class OnboardingNotFoundException() : Exception("Onboarding record unavailable.");
