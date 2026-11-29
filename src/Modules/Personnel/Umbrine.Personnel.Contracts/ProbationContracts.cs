using System.Text.Json.Serialization;

namespace Umbrine.Personnel.Contracts;

public static class ProbationPermissions
{
    public const string MaintainPresets = "personnel.probation.maintain-presets";
    public const string Prepare = "personnel.probation.prepare";
    public const string Decide = "personnel.probation.decide";
    public const string Extend = "personnel.probation.extend";
    public const string Cancel = "personnel.probation.cancel";
}

[JsonConverter(typeof(JsonStringEnumConverter<ProbationState>))]
public enum ProbationState
{
    Active = 1,
    Completed = 2,
    Cancelled = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<ProbationOutcome>))]
public enum ProbationOutcome
{
    Successful = 1,
    Unsuccessful = 2,
}

[JsonConverter(typeof(JsonStringEnumConverter<ProbationReviewScope>))]
public enum ProbationReviewScope
{
    FullJobProfile = 1,
    ManualFull = 2,
    ManualPartial = 3,
}

[JsonConverter(typeof(JsonStringEnumConverter<ProbationStageRole>))]
public enum ProbationStageRole
{
    Employee = 1,
    Mentor = 2,
}

public sealed record ProbationStage(string Name, ProbationStageRole Role);

public sealed record ProbationCheckIn(string Name, int Day);

public sealed record ProbationReviewPlan(
    int PreparationLeadDays,
    int DueOffsetDays,
    ProbationReviewScope Scope,
    string? ProfileSlug,
    int? ProfileRevision,
    IReadOnlyList<ProbationStage> Stages
);

public sealed record ProbationPlan(
    string Expectations,
    IReadOnlyList<ProbationCheckIn> CheckIns,
    ProbationReviewPlan Review
);

public sealed record ProbationPresetSettings(string Name, int DurationDays, ProbationPlan Plan);

public sealed record ProbationPreset(Guid Id, long Version, ProbationPresetSettings Settings);

public sealed record SaveProbationPreset(ProbationPresetSettings Settings, long ExpectedVersion);

public sealed record ProbationCaseSetup(
    ProbationPlan Plan,
    Guid? MentorUserId,
    Guid? ConsolidatorUserId,
    Guid? ApproverUserId,
    string HrNotes
);

public sealed record ApplyProbationPreset(
    string PersonSlug,
    Guid PresetId,
    long ExpectedPresetVersion,
    DateOnly StartOn,
    Guid? MentorUserId,
    Guid? EmploymentPeriodId = null
);

public sealed record SaveProbationSetup(ProbationCaseSetup Setup, long ExpectedVersion);

public sealed record ProbationVersion(long ExpectedVersion);

public sealed record ContributeToProbation(
    string Comment,
    string? EvidenceUrl,
    long ExpectedVersion
);

public sealed record ExtendProbation(DateOnly EndOn, string Reason, long ExpectedVersion);

public sealed record CancelProbation(string Reason, long ExpectedVersion);

public sealed record DecideProbation(ProbationOutcome Outcome, string Note, long ExpectedVersion);

public sealed record ProbationCaseSummary(
    Guid Id,
    string PersonName,
    DateOnly StartOn,
    DateOnly EndOn,
    ProbationState State,
    ProbationOutcome? Outcome,
    bool IsOwnCase
);

public sealed record ProbationDatedCheckIn(string Name, DateOnly On);

public sealed record ProbationHistoryEntry(
    Guid Id,
    DateTimeOffset OccurredAt,
    string ActorName,
    string Action,
    string? Note,
    string? EvidenceUrl,
    DateOnly? PreviousEndOn,
    DateOnly? EndOn,
    ProbationOutcome? Outcome,
    ProbationCaseSetup? Setup
);

public sealed record ProbationHrDetails(
    ProbationPreset AppliedPreset,
    ProbationCaseSetup Setup,
    DateOnly PrepareOn,
    DateOnly ReviewDueOn,
    bool CanEditSetup,
    bool CanEditReviewSetup,
    bool CanPrepareReview,
    bool CanDecide,
    bool CanExtend,
    bool CanCancel
);

public sealed record ProbationCaseDetail(
    ProbationCaseSummary Case,
    long Version,
    DateOnly OriginalEndOn,
    string Expectations,
    IReadOnlyList<ProbationDatedCheckIn> CheckIns,
    string? MentorName,
    Guid? ReviewId,
    bool AwaitingPersonnelDecision,
    bool CanContribute,
    IReadOnlyList<ProbationHistoryEntry> History,
    ProbationHrDetails? Hr
);

/// <summary>An applied person for whom assigned HR can prepare probation.</summary>
public sealed record ProbationSubject(
    string Slug,
    string Name,
    bool HasRecordedEmployment,
    ProbationEmploymentPeriod? OpenEmploymentPeriod
);

/// <summary>The open employment period and the start date it supplies to probation.</summary>
public sealed record ProbationEmploymentPeriod(Guid Id, DateOnly StartOn);

public sealed record ProbationMember(Guid UserId, string Name);

public sealed record ProbationProfile(string Slug, int Revision, string Name);

/// <summary>Owns organization presets, Personnel case participation and the separate HR decision.</summary>
/// <remarks>Every operation rechecks current tenant membership. HR case authority requires both a
/// current responsibility for the person and the operation's grant. Employee admission requires
/// the current trusted account link. Stale writes conflict and accepted changes retain audit history.</remarks>
public interface IProbations
{
    /// <summary>Lists own and currently assigned, authorized cases using only shared fields.</summary>
    Task<IReadOnlyList<ProbationCaseSummary>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Reads admitted case details, excluding HR-only setup and history from the employee.</summary>
    Task<ProbationCaseDetail> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Lists presets for organization preset maintainers or case preparers.</summary>
    Task<IReadOnlyList<ProbationPreset>> ListPresetsAsync(CancellationToken cancellationToken);

    /// <summary>Lists applied people for whom the caller can prepare a case, with their open employment periods.</summary>
    Task<IReadOnlyList<ProbationSubject>> ListSubjectsAsync(CancellationToken cancellationToken);

    /// <summary>Lists active organization accounts for preparers to select review responsibilities.</summary>
    Task<IReadOnlyList<ProbationMember>> ListMembersAsync(CancellationToken cancellationToken);

    /// <summary>Searches published job profiles for preset or case setup.</summary>
    Task<IReadOnlyList<ProbationProfile>> ListProfilesAsync(
        string? search,
        CancellationToken cancellationToken
    );

    /// <summary>Creates a reusable organization preset under the dedicated maintenance grant.</summary>
    Task<ProbationPreset> CreatePresetAsync(
        ProbationPresetSettings settings,
        CancellationToken cancellationToken
    );

    /// <summary>Revises an observed preset and preserves the exact prior settings in history.</summary>
    Task<ProbationPreset> SavePresetAsync(
        Guid id,
        SaveProbationPreset request,
        CancellationToken cancellationToken
    );

    /// <summary>Applies an exact preset version and establishes the original case dates.</summary>
    Task<ProbationCaseDetail> ApplyPresetAsync(
        ApplyProbationPreset request,
        CancellationToken cancellationToken
    );

    /// <summary>Revises shared and private case setup while preserving the applied defaults.</summary>
    Task<ProbationCaseDetail> SaveSetupAsync(
        Guid id,
        SaveProbationSetup request,
        CancellationToken cancellationToken
    );

    /// <summary>Prepares one ordinary Growth draft. Retries return the existing linked review.</summary>
    Task<ProbationCaseDetail> PrepareReviewAsync(
        Guid id,
        ProbationVersion request,
        CancellationToken cancellationToken
    );

    /// <summary>Records the employee's shared comment and optional HTTP or HTTPS evidence reference.</summary>
    Task<ProbationCaseDetail> ContributeAsync(
        Guid id,
        ContributeToProbation request,
        CancellationToken cancellationToken
    );

    /// <summary>Moves the current end date forward, preserving the original dates and review lifecycle.</summary>
    Task<ProbationCaseDetail> ExtendAsync(
        Guid id,
        ExtendProbation request,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels an active case with a shared reason, leaving any review to Growth.</summary>
    Task<ProbationCaseDetail> CancelAsync(
        Guid id,
        CancelProbation request,
        CancellationToken cancellationToken
    );

    /// <summary>Records a human Personnel outcome following an approved supporting review.</summary>
    Task<ProbationCaseDetail> DecideAsync(
        Guid id,
        DecideProbation request,
        CancellationToken cancellationToken
    );
}

public sealed class ProbationNotFoundException : Exception;
