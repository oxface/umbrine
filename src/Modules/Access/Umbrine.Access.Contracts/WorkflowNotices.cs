using System.Text.Json.Serialization;

namespace Umbrine.Access.Contracts;

/// <summary>Projects notices visible to the current actor in the selected organization.</summary>
public interface IWorkflowNoticeSource
{
    Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(CancellationToken cancellationToken);
}

public sealed record WorkflowNoticeKey(string Kind, Guid SubjectId, long Occurrence = 0);

[JsonConverter(typeof(JsonStringEnumConverter<WorkflowNoticePortal>))]
public enum WorkflowNoticePortal
{
    Employee = 1,
    Projects = 2,
    Hiring = 3,
    Organization = 4,
}

public sealed record WorkflowNotice(
    WorkflowNoticeKey Key,
    DateTimeOffset ActivityAt,
    WorkflowNoticePortal Portal,
    string Path,
    string? Title,
    DateTimeOffset? DueAt = null
);

/// <summary>Stores delivery and read state for the admitted recipient after the source checks access.</summary>
public interface IWorkflowNoticeReceipts
{
    Task<IReadOnlyList<WorkflowNoticeReceipt>> ListCurrentAsync(
        IReadOnlyCollection<Guid> subjectIds,
        CancellationToken cancellationToken
    );

    Task MarkReadAsync(WorkflowNoticeKey key, CancellationToken cancellationToken);

    Task<Guid?> ClaimEmailAsync(WorkflowNoticeKey key, CancellationToken cancellationToken);

    Task CompleteEmailAsync(WorkflowNoticeKey key, Guid lease, CancellationToken cancellationToken);
}

public sealed record WorkflowNoticeReceipt(WorkflowNoticeKey Key, bool IsRead, bool WasEmailed);
