namespace Umbrine.Projects.Contracts;

public sealed record ReviewedProject(Guid Id, string Name);

public sealed record ReportingAssignmentWindow(DateOnly StartsOn, DateOnly EndsOn);

public sealed record AssignedReportingProject(
    Guid Id,
    string Name,
    IReadOnlyList<ProjectArticle> Articles,
    IReadOnlyList<ReportingAssignmentWindow> Windows
);

public sealed record ProjectReviewDesignation(
    Guid Id,
    string Name,
    ProjectTimeReportReviewer Reviewers,
    Guid? CustomerAccountId,
    string? CustomerAccountName
);

/// <summary>Identifies the eligible current approver and the committed designation time, if recorded.</summary>
public sealed record OvertimeApproverDesignation(
    Guid PersonId,
    Guid? OccurrenceId,
    DateTimeOffset? DesignatedAt
);

/// <summary>Identifies a committed designation change and the current loss of availability, if later.</summary>
public sealed record ProjectDesignationTiming(Guid OccurrenceId, DateTimeOffset EffectiveAt);

/// <summary>Effective timing of reviewer and overtime approver changes for a project.</summary>
public sealed record ProjectDesignationTimes(
    ProjectDesignationTiming? Reviewers,
    ProjectDesignationTiming? OvertimeApprover
);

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

    /// <summary>Lists project attribution options with the caller's covered dates in the requested range.</summary>
    Task<IReadOnlyList<AssignedReportingProject>> ListAssignedReportingProjectsAsync(
        Guid personId,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    );

    /// <summary>Lists projects for which the given Personnel identity is currently designated reviewer.</summary>
    Task<IReadOnlyList<Guid>> ListReviewedProjectIdsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists identities and names of projects the given Personnel identity currently reviews.</summary>
    Task<IReadOnlyList<ReviewedProject>> ListReviewedProjectsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists project names and current reviewer designations in the admitted organization.</summary>
    /// <remarks>The consuming operation must authorize organization-wide reporting oversight first.</remarks>
    Task<IReadOnlyList<ProjectReviewDesignation>> ListReviewDesignationsAsync(
        CancellationToken cancellationToken
    );

    /// <summary>Lists the current review designations and account names for a reviewer's projects.</summary>
    Task<IReadOnlyList<ProjectReviewDesignation>> ListReviewedProjectDesignationsAsync(
        Guid reviewerPersonId,
        CancellationToken cancellationToken
    );

    /// <summary>Lists unique participants with an assignment overlapping the inclusive date range.</summary>
    /// <remarks>The consuming module must authorize the project before calling.</remarks>
    Task<IReadOnlyList<Guid>> ListAssignedPersonIdsAsync(
        Guid projectId,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken
    );

    /// <summary>Lists internal projects and their configured articles for absence attribution.</summary>
    Task<IReadOnlyList<Project>> ListInternalProjectsAsync(CancellationToken cancellationToken);

    /// <summary>Returns the current primary and substitute reviewer configuration for an existing project.</summary>
    Task<ProjectTimeReportReviewer?> FindReviewersAsync(
        Guid projectId,
        CancellationToken cancellationToken
    );

    /// <summary>Reads current reviewer designations for the requested reporting projects.</summary>
    /// <remarks>The consuming operation must establish the caller's scope for each supplied project.</remarks>
    Task<IReadOnlyDictionary<Guid, ProjectTimeReportReviewer>> ListReviewersAsync(
        Guid[] projectIds,
        CancellationToken cancellationToken
    );

    /// <summary>Returns the current overtime approver for the project, when designated.</summary>
    Task<Guid?> FindOvertimeApproverAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>Reads current eligible overtime approvers with their committed designation times.</summary>
    /// <remarks>The consuming operation must establish the caller's scope for the requested projects.</remarks>
    Task<
        IReadOnlyDictionary<Guid, OvertimeApproverDesignation>
    > ListOvertimeApproverDesignationsAsync(Guid[] projectIds, CancellationToken cancellationToken);

    /// <summary>Reads effective designation timing for the supplied projects, including eligibility losses.</summary>
    /// <remarks>The consuming operation must establish the caller's scope for the requested projects.
    /// Timing is not an authority check; consumers use the effective designations to identify blocked work.</remarks>
    Task<IReadOnlyDictionary<Guid, ProjectDesignationTimes>> ListDesignationTimesAsync(
        Guid[] projectIds,
        CancellationToken cancellationToken
    );

    /// <summary>Lists only projects where the supplied Personnel identity is the current overtime approver.</summary>
    Task<IReadOnlyList<Guid>> ListOvertimeProjectIdsAsync(
        Guid personId,
        CancellationToken cancellationToken
    );
}
