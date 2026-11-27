using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PlanningAssistance;

internal sealed class PlanningDraftConversationRow : Umbrine.Growth.Assistance.IGrowthDraftState
{
    public Guid OrganizationId { get; set; }
    public Guid Id { get; set; }
    public Guid? RoadmapId { get; set; }
    public string? SkillSlug { get; set; }
    public string? ProfileSlug { get; set; }
    public Guid OwnerId { get; set; }
    public System.Text.Json.JsonDocument SelectedRequirements { get; set; } = null!;
    public GrowthDraftKind Kind { get; set; }
    public long Version { get; set; } = 1;
    public string Status { get; set; } = "preparing";
    public string SourceKey { get; set; } = "";
    public string WorkflowVersion { get; set; } = PlanningDraftWorkflow.Version;
    public string Model { get; set; } = PlanningDraftAgent.Model;
    public string Deployment { get; set; } = "";
    public string? CheckpointId { get; set; }
    public string? SessionId { get; set; }
    public string? RequestId { get; set; }
    public JsonDocument? Proposal { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
