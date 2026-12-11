using System.Text.Json.Serialization;

namespace Umbrine.Access.Contracts;

/// <summary>Projects notices visible to the current actor in the selected organization.</summary>
public interface IWorkflowNoticeSource
{
    Task<IReadOnlyList<WorkflowNotice>> ListCurrentAsync(CancellationToken cancellationToken);

    /// <summary>Rechecks one notice against live state, returning it only when its exact key is still current.</summary>
    /// <remarks>
    /// Delivery calls this after claiming a send lease. Override it to answer a kind without the
    /// full listing, keeping the same catalogue, authority and occurrence checks as
    /// <see cref="ListCurrentAsync"/>; a different occurrence of the subject is not a match.
    /// The default lists every current notice and selects the key.
    /// </remarks>
    async Task<WorkflowNotice?> FindCurrentAsync(
        WorkflowNoticeKey key,
        CancellationToken cancellationToken
    ) => (await ListCurrentAsync(cancellationToken)).SingleOrDefault(item => item.Key == key);
}

/// <summary>
/// Names the static class whose <c>const string</c> fields are every notice kind a source can emit.
/// </summary>
/// <remarks>
/// Declare it on each <see cref="IWorkflowNoticeSource"/> implementation, one constant per kind,
/// including kinds emitted only under some conditions, and build keys from those constants. The
/// host sends email only for kinds it has a subject for, and architecture tests compare the
/// catalogues with its subjects.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class WorkflowNoticeKindsAttribute(Type catalogue) : Attribute
{
    public Type Catalogue { get; } = catalogue;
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
