using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Contracts.Considerations.Preparation;

public sealed record PreparedMaterial(string Slug, int Revision, Guid PersonId)
{
    public bool IsBackup { get; init; }
    public string Rationale { get; init; } = "";

    /// <summary>Interviewer-only candidate aiming, conditional probes and stopping points; shared library text is unchanged.</summary>
    public string? DiscussionGuide { get; init; }

    /// <summary>Optional budget for this use; null retains the library estimate. A shorter use must explain its reduced scope.</summary>
    public int? PlannedMinutes { get; init; }

    private PreparedMaterial()
        : this("", 1, Guid.Empty) { }
}

public sealed record InterviewSectionSelection(
    string SectionKey,
    IReadOnlyList<Guid> ParticipantIds,
    IReadOnlyList<PreparedMaterial> Materials
)
{
    private readonly List<Guid> participantIds = ParticipantIds is null
        ? null!
        : ParticipantIds.ToList();
    private readonly List<PreparedMaterial> materials = Materials is null
        ? null!
        : Materials.ToList();

    private InterviewSectionSelection()
        : this("", [], []) { }

    public IReadOnlyList<Guid> ParticipantIds
    {
        get => participantIds?.AsReadOnly()!;
        init => participantIds = value is null ? null! : value.ToList();
    }
    public IReadOnlyList<PreparedMaterial> Materials
    {
        get => materials?.AsReadOnly()!;
        init => materials = value is null ? null! : value.ToList();
    }
    public string DeliveryNotes { get; init; } = "";
}

public sealed record PreparedInterviewSection(
    OpeningBlueprintSection Section,
    InterviewSectionSelection Selection
);

public sealed record PreparationMaterial(
    string Slug,
    int Revision,
    InterviewContentKind Kind,
    string Name,
    int? EstimatedMinutes,
    string? TechnologyContext,
    IReadOnlyList<string> CriterionSlugs
);

public sealed record InterviewSectionFeasibility(
    string SectionKey,
    int AvailableKnownMinutes,
    int AvailableUnknownDurations,
    int SelectedKnownMinutes,
    int SelectedUnknownDurations,
    IReadOnlyList<string> WarningCodes,
    IReadOnlyList<string> CoveredCriterionSlugs
);

public sealed record InterviewPreparationKitQuestion(
    string SectionKey,
    string Slug,
    int Revision,
    string Name,
    PreparationMaterial? Material,
    IReadOnlyList<Guid> EligiblePersonIds
);

public sealed record InterviewPreparationDetail(
    string ConsiderationSlug,
    long Version,
    string SourceVersion,
    bool IsSourceChanged,
    string Name,
    int? TotalMinutes,
    IReadOnlyList<PreparedInterviewSection> Sections,
    IReadOnlyList<PreparationMaterial> SelectedMaterials,
    IReadOnlyList<InterviewSectionFeasibility> Analysis,
    OpeningBlueprintDetail Blueprint,
    OpeningInterviewerPoolDetail Pool,
    int ActivityKey = 0,
    bool MissingRequiredLibraryQuestion = false,
    bool HasUnavailableActivityMaterials = false
)
{
    public IReadOnlyList<InterviewPreparationKitQuestion> KitQuestions { get; init; } = [];
}

public sealed record SaveInterviewPreparation(
    IReadOnlyList<InterviewSectionSelection> Sections,
    long ExpectedVersion,
    string ExpectedSourceVersion
);

/// <summary>Prepares a private candidate case using named Opening-pool participants and published library material.</summary>
/// <remarks>Case visibility, Opening/criterion, pool and library viewing are required. Writes also require case maintenance,
/// check preparation/source versions and atomically commit snapshots and case audit. Selecting participants grants no access.
/// Personal exclusions affect only the corresponding participant; their private reasons are never returned. Feasibility is advisory.
/// The preparation retains its selected revisions and blueprint snapshot until explicitly saved against current sources.</remarks>
public interface IInterviewPreparationService
{
    Task<InterviewPreparationDetail> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken,
        int activityKey = 0
    );

    Task<InterviewPreparationDetail> SaveAsync(
        string considerationSlug,
        SaveInterviewPreparation request,
        CancellationToken cancellationToken,
        int activityKey = 0
    );

    /// <summary>Lists current published, matching material eligible for one assigned participant in a current blueprint section.</summary>
    Task<PagedResult<PreparationMaterial>> ListMaterialsAsync(
        string considerationSlug,
        string sectionKey,
        Guid personId,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken,
        int activityKey = 0
    );
}
