namespace Umbrine.Projects.Contracts;

/// <summary>Provides attribution and configured reviewers within the admitted organization to Time Reporting.</summary>
/// <remarks>The consuming application enforces actor linkage, attribution and review authority.
/// This contract is for trusted module operations and is not exposed directly over HTTP.</remarks>
public interface IProjectTimeReportingDirectory
{
    /// <summary>Returns the project and its configured articles when participation covers the work date.</summary>
    Task<Project?> FindProjectForWorkDateAsync(
        Guid personId,
        DateOnly workDate,
        Guid projectId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists projects and configured articles covered by the person's assignments on the work date.</summary>
    Task<IReadOnlyList<Project>> ListProjectsForWorkDateAsync(
        Guid personId,
        DateOnly workDate,
        CancellationToken cancellationToken
    );

    /// <summary>Lists projects for which the given Personnel identity is currently designated reviewer.</summary>
    Task<IReadOnlyList<Guid>> ListReviewedProjectIdsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists internal projects and their configured articles for absence attribution.</summary>
    Task<IReadOnlyList<Project>> ListInternalProjectsAsync(CancellationToken cancellationToken);

    /// <summary>Returns the current primary and substitute reviewer configuration for an existing project.</summary>
    Task<ProjectTimeReportReviewer?> FindReviewersAsync(
        Guid projectId,
        CancellationToken cancellationToken
    );
}
