using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveAssistance;

internal sealed class ObjectiveAssistanceConversationRow
    : Umbrine.Growth.Assistance.IGrowthDraftState
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid ObjectiveId { get; init; }
    public Guid OwnerId { get; init; }
    public Guid OwnerPersonId { get; init; }
    public ObjectiveAssistanceKind Kind { get; init; }
    public long Version { get; set; } = 1;
    public string Status { get; set; } = "review";
    public string SourceKey { get; set; } = "";
    public string WorkflowVersion { get; init; } = ObjectiveAssistanceWorkflow.Version;
    public string Model { get; init; } = ObjectiveAssistanceAgent.DefaultModel;
    public string Deployment { get; set; } = "";
    public string? CheckpointId { get; set; }
    public string? SessionId { get; set; }
    public string? RequestId { get; set; }
    public ObjectiveAssistanceProposalData? Proposal { get; set; }
    public List<ObjectiveCoverageRequirementData> Requirements { get; set; } = [];
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class ObjectiveAssistanceProposalData
{
    public ObjectivePlanProposalData? Objective { get; set; }
    public string Narrative { get; set; } = "";
    public List<ObjectiveCoverageData> Coverage { get; set; } = [];

    internal static ObjectiveAssistanceProposalData From(ObjectiveAssistanceProposal proposal) =>
        new()
        {
            Objective = proposal.Objective is { } plan
                ? new()
                {
                    Title = plan.Title,
                    Activities = plan.Activities,
                    EvidenceExpectations = plan.EvidenceExpectations,
                    DueOn = plan.DueOn,
                    Requirements = plan.Requirements.ToList(),
                }
                : null,
            Narrative = proposal.Narrative,
            Coverage = proposal
                .Coverage.Select(x => new ObjectiveCoverageData
                {
                    RequirementKey = x.RequirementKey,
                    Outcome = x.Outcome,
                    Explanation = x.Explanation,
                    EvidenceKeys = x.EvidenceKeys.ToArray(),
                    VerificationQuestions = x.VerificationQuestions.ToArray(),
                })
                .ToList(),
        };

    internal ObjectiveAssistanceProposal ToDetail() =>
        new(
            Objective is { } plan
                ? new(
                    plan.Title,
                    plan.Activities,
                    plan.EvidenceExpectations,
                    plan.DueOn,
                    plan.Requirements.ToArray()
                )
                : null,
            Narrative,
            Coverage
                .Select(x => new ObjectiveCoverageItem(
                    x.RequirementKey,
                    x.Outcome,
                    x.Explanation,
                    x.EvidenceKeys,
                    x.VerificationQuestions
                ))
                .ToArray()
        );
}

internal sealed class ObjectivePlanProposalData
{
    public string Title { get; set; } = "";
    public string Activities { get; set; } = "";
    public string EvidenceExpectations { get; set; } = "";
    public DateOnly? DueOn { get; set; }
    public List<ObjectiveRequirement> Requirements { get; set; } = [];
}

internal sealed class ObjectiveCoverageData
{
    public string RequirementKey { get; set; } = "";
    public CoverageOutcome Outcome { get; set; }
    public string Explanation { get; set; } = "";
    public string[] EvidenceKeys { get; set; } = [];
    public string[] VerificationQuestions { get; set; } = [];
}

/// <summary>Append-only, explicitly attached advisory snapshot. Private instructions and dialogue are excluded.</summary>
internal sealed class ObjectiveAssistanceResultRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid ObjectiveId { get; init; }
    public ObjectiveAssistanceKind Kind { get; init; }
    public DateTimeOffset AppliedAt { get; init; }
    public string SourceKey { get; init; } = "";
    public JsonDocument Content { get; init; } = null!;

    internal AppliedObjectiveAssistance Read() =>
        Content.Deserialize<AppliedObjectiveAssistance>(JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Missing applied assistance snapshot.");
}

internal sealed class ObjectiveCoverageRequirementData
{
    public string Key { get; set; } = "";
    public string Description { get; set; } = "";
    public ObjectiveRequirement? Reference { get; set; }

    internal static ObjectiveCoverageRequirementData From(ObjectiveCoverageRequirement value) =>
        new()
        {
            Key = value.Key,
            Description = value.Description,
            Reference = value.Reference,
        };

    internal ObjectiveCoverageRequirement ToDetail() => new(Key, Description, Reference);
}
