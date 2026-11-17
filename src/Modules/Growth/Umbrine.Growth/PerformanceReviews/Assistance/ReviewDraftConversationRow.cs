using System.Text.Json;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews.Assistance;

internal sealed class ReviewDraftConversationRow : Umbrine.Growth.Assistance.IGrowthDraftState
{
    public Guid OrganizationId { get; set; }
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public Guid OwnerId { get; set; }
    public Guid? ParticipantId { get; set; }
    public ReviewAssistanceKind Kind { get; set; }
    public long Version { get; set; } = 1;
    public string Status { get; set; } = "preparing";
    public string SourceKey { get; set; } = "";
    public string WorkflowVersion { get; set; } = ReviewDraftWorkflow.Version;
    public string Model { get; set; } = ReviewDraftAgent.Model;
    public string Deployment { get; set; } = "";
    public string? CheckpointId { get; set; }
    public string? SessionId { get; set; }
    public string? RequestId { get; set; }
    public JsonDocument? Proposal { get; set; }
    public JsonDocument? CoverageSource { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
