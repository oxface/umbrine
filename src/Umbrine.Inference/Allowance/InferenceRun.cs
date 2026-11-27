using System.Text.Json.Serialization;

namespace Umbrine.Inference.Allowance;

[JsonConverter(typeof(JsonStringEnumConverter<InferenceRunStatus>))]
public enum InferenceRunStatus
{
    Running = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4,
}

internal sealed class InferenceRun
{
    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? FinishedAt { get; init; }
    public InferenceRunStatus Status { get; init; } = InferenceRunStatus.Running;
    public long ReservedTokens { get; init; }
    public long? ReportedTokens { get; init; }
}
