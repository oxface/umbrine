using System.Text.Json.Serialization;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<GrowthDraftKind>))]
public enum GrowthDraftKind
{
    Baseline = 1,
    Objectives = 2,
    Skill = 3,
    JobProfile = 4,
    SkillTags = 5,
}

public sealed record GrowthDraftTarget(
    GrowthDraftKind Kind,
    Guid? RoadmapId,
    string? SkillSlug,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? ProfileSlug = null
);

public sealed record GrowthBaselineProposal(
    RoadmapBaseline Content,
    IReadOnlyList<string> SourceKeys
);

public sealed record SuggestedSkillTag(Guid Id, string Name, string Group, string Reason);

public sealed record GrowthPlanningProposal(
    IReadOnlyList<GrowthBaselineProposal> Baselines,
    IReadOnlyList<RoadmapObjectiveDraft> Objectives,
    SkillDraft? Skill,
    IReadOnlyList<string> Questions
)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TargetProfileDraft? Profile { get; init; }

    /// <summary>Server-resolved names and labels for <see cref="Profile"/> requirements, in the same order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<ProfileRequirementDetail>? ProfileRequirements { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<SuggestedSkillTag>? Tags { get; init; }
}

public sealed record GrowthDraftMessage(
    Guid Id,
    string Role,
    string Text,
    GrowthPlanningProposal? Proposal,
    DateTimeOffset At
);

public sealed record GrowthDraftConversation(
    Guid Id,
    long Version,
    GrowthDraftTarget Target,
    IReadOnlyList<ObjectiveRequirement> SelectedRequirements,
    string Status,
    bool IsStale,
    GrowthPlanningProposal? Proposal,
    IReadOnlyList<GrowthDraftMessage> Messages
);

public sealed record GenerateGrowthDraft(
    GrowthDraftTarget Target,
    long ExpectedTargetVersion,
    string Instruction,
    IReadOnlyList<ObjectiveRequirement> SelectedRequirements
);

public sealed record RefineGrowthDraft(long ExpectedVersion, string Instruction);

public sealed record ApplyGrowthDraft(
    long ExpectedVersion,
    long ExpectedTargetVersion,
    IReadOnlyList<int> SelectedItems
);

public sealed record GrowthDraftApplication(
    RoadmapDetail? Roadmap,
    SkillDetail? Skill,
    IReadOnlyList<RoadmapObjectiveDetail> Objectives,
    TargetProfileDetail? Profile = null
);

/// <summary>Author-private planning and framework assistance through the shared native reviewed-draft graph.</summary>
/// <remarks>Every operation rechecks own-person or framework-maintenance authority. Published sources are pinned;
/// explicit selective adoption uses the ordinary business write cores atomically with the native decision.
/// Proposals cannot confirm proficiency, publish framework definitions, request agreement or submit work.</remarks>
public interface IGrowthPlanningAssistance
{
    /// <summary>Checks target admission and inference/organization allowance configuration.</summary>
    Task<GrowthAssistanceStatus> StatusAsync(
        GrowthDraftTarget target,
        CancellationToken cancellationToken
    );

    /// <summary>Reads only the caller's latest private conversation for the admitted target.</summary>
    /// <remarks>
    /// Omits superseded initial failures. The remaining initial failure is a fallback only when no
    /// other eligible conversation exists. Explicitly discarded proposals remain eligible.
    /// </remarks>
    Task<GrowthDraftConversation?> LatestAsync(
        GrowthDraftTarget target,
        CancellationToken cancellationToken
    );

    /// <summary>Captures authorized sources and starts a recoverable draft without business locks during inference.</summary>
    /// <remarks>
    /// A provider failure or allowance denial can record a failed turn and supersede earlier failed
    /// initial attempts for the same author and target before returning an error. These writes require
    /// live source access after the failure-retention lock is acquired.
    /// </remarks>
    Task<GrowthDraftConversation> GenerateAsync(
        GenerateGrowthDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Resumes with freshly captured sources and retained private conversation history.</summary>
    Task<GrowthDraftConversation> RefineAsync(
        Guid id,
        RefineGrowthDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Applies selected proposal rows or an entire framework draft after source/version validation. Makes no provider call.</summary>
    Task<GrowthDraftApplication> ApplyAsync(
        Guid id,
        ApplyGrowthDraft request,
        CancellationToken cancellationToken
    );

    /// <summary>Discards an owned pending proposal without business writes or inference.</summary>
    Task DiscardAsync(Guid id, long expectedVersion, CancellationToken cancellationToken);
}

public sealed class GrowthPlanningAssistanceUnavailableException : Exception;
