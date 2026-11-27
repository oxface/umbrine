using System.Text.Json.Serialization;

namespace Umbrine.Projects.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectStatus>))]
public enum ProjectStatus
{
    Active = 1,
    Completed = 2,
    Cancelled = 3,
}

public sealed record ProjectAssignmentEnding(
    Guid AssignmentId,
    Guid PersonId,
    string Responsibility,
    DateOnly StartsOn,
    DateOnly? EndsOn
);

public sealed record ConfirmedAssignmentEnding(Guid AssignmentId, DateOnly? EndsOn);

public sealed record CompleteProject(
    DateOnly EndsOn,
    IReadOnlyList<ConfirmedAssignmentEnding> Assignments
);

public sealed record CancelProject(
    DateOnly EndsOn,
    string Reason,
    IReadOnlyList<ConfirmedAssignmentEnding> Assignments
);

/// <summary>Closes project participation and customer relationships as separate decisions.</summary>
public interface IProjectLifecycle
{
    /// <summary>Previews assignment endings for a project decision on the specified date.</summary>
    Task<IReadOnlyList<ProjectAssignmentEnding>> PreviewAsync(
        Guid projectId,
        DateOnly endsOn,
        CancellationToken cancellationToken
    );

    /// <summary>Completes the project and applies the confirmed assignment endings together.</summary>
    Task<Project> CompleteAsync(
        Guid projectId,
        CompleteProject request,
        CancellationToken cancellationToken
    );

    /// <summary>Cancels the project and applies the confirmed assignment endings together.</summary>
    Task<Project> CancelAsync(
        Guid projectId,
        CancelProject request,
        CancellationToken cancellationToken
    );

    /// <summary>Closes a customer account after all its projects have been resolved.</summary>
    Task<CustomerAccount> CloseCustomerAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken
    );
}

public sealed class ProjectLifecycleConflictException()
    : Exception("The project or its assignments changed.");
