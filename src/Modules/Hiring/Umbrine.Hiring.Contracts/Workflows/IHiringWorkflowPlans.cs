using System.Text.Json.Serialization;
using Umbrine.Hiring.Contracts.Openings.Blueprints;

namespace Umbrine.Hiring.Contracts.Workflows;

[JsonConverter(typeof(JsonStringEnumConverter<HiringStageKind>))]
public enum HiringStageKind
{
    ApplicationReview = 1,
    Assessment = 2,
    Offer = 3,
}

public sealed record HiringKitQuestion(
    string SectionKey,
    string Slug,
    int Revision,
    string Name = ""
);

public sealed record HiringInterviewActivity(
    string Name,
    OpeningBlueprintContent Blueprint,
    bool RequiresLibraryQuestion = false,
    int RequiredAssessorCount = 1,
    IReadOnlyList<HiringKitQuestion>? KitQuestions = null
);

public sealed record HiringWorkflowStage(
    string Name,
    HiringStageKind Kind,
    IReadOnlyList<string> ApproverRoles,
    IReadOnlyList<HiringInterviewActivity> Interviews
);

public sealed record HiringWorkflowTemplate(
    Guid Id,
    int Revision,
    string Name,
    IReadOnlyList<HiringWorkflowStage> Stages
);

public sealed record PublishHiringWorkflowTemplate(
    Guid? TemplateId,
    int ExpectedRevision,
    string Name,
    IReadOnlyList<HiringWorkflowStage> Stages
);

public sealed record AdoptHiringWorkflow(Guid TemplateId, int Revision, long ExpectedVersion);

public sealed record SaveHiringWorkflowBlueprint(
    int StagePosition,
    int InterviewPosition,
    OpeningBlueprintContent Blueprint,
    long ExpectedVersion,
    string ExpectedOpeningSourceVersion,
    bool? RequiresLibraryQuestion = null,
    int? RequiredAssessorCount = null,
    IReadOnlyList<HiringKitQuestion>? KitQuestions = null
);

public sealed record OpeningHiringWorkflow(
    long Version,
    HiringWorkflowTemplate Template,
    IReadOnlyList<string> UnmatchedCriteria,
    IReadOnlyList<string> UncoveredCriteria
);

/// <summary>Publishes reusable Hiring workflows and explicitly adopts revisions on individual Openings.</summary>
/// <remarks>Published revisions are immutable. Opening authority and the current effective Opening requirements govern adoption and coverage.</remarks>
public interface IHiringWorkflowPlans
{
    Task<IReadOnlyList<HiringWorkflowTemplate>> ListAsync(CancellationToken cancellationToken);

    Task<HiringWorkflowTemplate> PublishAsync(
        PublishHiringWorkflowTemplate request,
        CancellationToken cancellationToken
    );

    Task<OpeningHiringWorkflow?> GetAsync(string openingSlug, CancellationToken cancellationToken);

    Task<OpeningHiringWorkflow> AdoptAsync(
        string openingSlug,
        AdoptHiringWorkflow request,
        CancellationToken cancellationToken
    );

    /// <summary>Updates one activity blueprint for future candidates on this Opening.</summary>
    Task<OpeningHiringWorkflow> SaveBlueprintAsync(
        string openingSlug,
        SaveHiringWorkflowBlueprint request,
        CancellationToken cancellationToken
    );
}
