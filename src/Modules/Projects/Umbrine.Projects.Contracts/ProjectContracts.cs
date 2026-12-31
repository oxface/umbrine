namespace Umbrine.Projects.Contracts;

public static class ProjectPermissions
{
    public const string ManageCatalogue = "projects.catalogue.manage";
    public const string ManageAssignments = "projects.assignments.manage";
    public const string ManageExpertRequests = "projects.expert-requests.manage";
}

public sealed record CustomerAccount(Guid Id, string Name, DateTimeOffset? ClosedAt = null);

public sealed record ProjectArticle(Guid Id, string Name);

public sealed record Project(
    Guid Id,
    string Name,
    Guid? CustomerAccountId,
    IReadOnlyList<ProjectArticle> Articles,
    ProjectStatus Status = ProjectStatus.Active,
    DateOnly? EndedOn = null,
    string? CancellationReason = null
);

public sealed record ProjectCatalogue(
    IReadOnlyList<CustomerAccount> CustomerAccounts,
    IReadOnlyList<Project> Projects
);

public sealed record CreateCustomerAccount(string Name);

public sealed record CreateProject(string Name, Guid? CustomerAccountId);

public sealed record RenameProject(string Name, string ExpectedName);

public sealed record AddProjectArticle(string Name);

public sealed record RenameProjectArticle(string Name, string ExpectedName);

public sealed record ProjectTimeReportReviewer(
    Guid? PersonId,
    Guid? SubstitutePersonId = null,
    Guid? PrimaryAdmissionToApprove = null,
    Guid? SubstituteAdmissionToApprove = null
)
{
    /// <summary>Lists the configured primary and, when set, substitute Personnel identities.</summary>
    public IReadOnlyList<Guid> ConfiguredPersonIds() =>
        PersonId is { } primary
            ? SubstitutePersonId is { } substitute
                ? [primary, substitute]
                : [primary]
            : [];
}

public sealed record ConfigureProjectTimeReportReviewer(
    Guid? PersonId,
    Guid? ExpectedPersonId,
    Guid? SubstitutePersonId = null,
    Guid? ExpectedSubstitutePersonId = null,
    Guid? ConfirmPrimaryAdmissionId = null,
    Guid? ConfirmSubstituteAdmissionId = null
);

public sealed record ProjectManager(Guid? PersonId);

public sealed record ConfigureProjectManager(Guid? PersonId, Guid? ExpectedPersonId);

public sealed record ProjectAssignmentCandidate(Guid Id, string DisplayName, string Slug);

public sealed record CreateProjectAssignment(
    Guid PersonId,
    string Responsibility,
    DateOnly StartsOn,
    DateOnly? EndsOn
);

public sealed record AssignProjectTeamMembers(
    Guid TeamId,
    IReadOnlyList<Guid> PersonIds,
    string Responsibility,
    DateOnly StartsOn,
    DateOnly? EndsOn
);

public sealed record EndProjectAssignment(DateOnly EndsOn);

public sealed record ProjectAssignment(
    Guid Id,
    Guid ProjectId,
    Guid PersonId,
    string Responsibility,
    DateOnly StartsOn,
    DateOnly? EndsOn
);

/// <summary>Manages customer accounts and projects in the selected organization.</summary>
public interface IProjectCatalogue
{
    /// <summary>Reads current customer relationship ownership and its recorded transfers.</summary>
    Task<DepartmentOwnershipWorkspace> GetCustomerAccountOwnershipAsync(
        Guid id,
        CancellationToken cancellationToken
    );

    /// <summary>Reads current project delivery ownership and its recorded transfers.</summary>
    Task<DepartmentOwnershipWorkspace> GetProjectOwnershipAsync(
        Guid id,
        CancellationToken cancellationToken
    );

    /// <summary>Transfers customer relationship ownership at the version last read.</summary>
    Task<DepartmentOwnershipWorkspace> TransferCustomerAccountOwnershipAsync(
        Guid id,
        ChangeDepartmentOwnership request,
        CancellationToken cancellationToken
    );

    /// <summary>Transfers project delivery ownership at the version last read.</summary>
    Task<DepartmentOwnershipWorkspace> TransferProjectOwnershipAsync(
        Guid id,
        ChangeDepartmentOwnership request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists accounts and projects for callers with catalogue or assignment management permission.</summary>
    Task<ProjectCatalogue> GetCatalogueAsync(CancellationToken cancellationToken);

    /// <summary>Creates an organization-owned customer account with catalogue management permission.</summary>
    Task<CustomerAccount> CreateCustomerAccountAsync(
        CreateCustomerAccount request,
        CancellationToken cancellationToken
    );

    /// <summary>Creates an internal project or a project belonging to an existing customer account.</summary>
    Task<Project> CreateProjectAsync(CreateProject request, CancellationToken cancellationToken);

    /// <summary>Changes a project’s name with catalogue management permission and the name last read.</summary>
    Task<Project> RenameProjectAsync(
        Guid projectId,
        RenameProject request,
        CancellationToken cancellationToken
    );

    /// <summary>Adds a named project-specific reporting article with catalogue management permission.</summary>
    Task<ProjectArticle> AddArticleAsync(
        Guid projectId,
        AddProjectArticle request,
        CancellationToken cancellationToken
    );

    /// <summary>Renames an article while preserving its identity and requiring the name last read.</summary>
    Task<ProjectArticle> RenameArticleAsync(
        Guid projectId,
        Guid articleId,
        RenameProjectArticle request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads the project's current manager for catalogue managers.</summary>
    Task<ProjectManager> GetManagerAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>Updates the project manager without granting access or leave approval authority.</summary>
    Task<ProjectManager> ConfigureManagerAsync(
        Guid projectId,
        ConfigureProjectManager request,
        CancellationToken cancellationToken
    );

    /// <summary>Lists applied Personnel identities linked to active organization members for catalogue managers.</summary>
    Task<IReadOnlyList<ProjectAssignmentCandidate>> ListReviewerCandidatesAsync(
        CancellationToken cancellationToken
    );

    /// <summary>Reads the primary and substitute reviewers with catalogue management permission.</summary>
    Task<ProjectTimeReportReviewer> GetTimeReportReviewerAsync(
        Guid projectId,
        CancellationToken cancellationToken
    );

    /// <summary>Sets or clears eligible project reviewers using the configuration last read.</summary>
    Task<ProjectTimeReportReviewer> ConfigureTimeReportReviewerAsync(
        Guid projectId,
        ConfigureProjectTimeReportReviewer request,
        CancellationToken cancellationToken
    );

    /// <summary>Reads the current overtime approver as a project catalogue maintainer.</summary>
    Task<ProjectOvertimeApprover> GetOvertimeApproverAsync(
        Guid projectId,
        CancellationToken cancellationToken
    );

    /// <summary>Replaces the overtime approver at the expected designation as a catalogue maintainer.</summary>
    Task<ProjectOvertimeApprover> ConfigureOvertimeApproverAsync(
        Guid projectId,
        ConfigureProjectOvertimeApprover request,
        CancellationToken cancellationToken
    );
}

/// <summary>Manages and reads dated individual project participation in the selected organization.</summary>
public interface IProjectAssignments
{
    /// <summary>Lists applied Personnel identities for callers with assignment management permission.</summary>
    Task<IReadOnlyList<ProjectAssignmentCandidate>> ListAssignmentCandidatesAsync(
        CancellationToken cancellationToken
    );

    /// <summary>Lists dated participation history for a project with assignment management permission.</summary>
    Task<IReadOnlyList<ProjectAssignment>> ListAssignmentsAsync(
        Guid projectId,
        CancellationToken cancellationToken
    );

    /// <summary>Records a distinct dated assignment for an applied Personnel record.</summary>
    Task<ProjectAssignment> CreateAssignmentAsync(
        Guid projectId,
        CreateProjectAssignment request,
        CancellationToken cancellationToken
    );

    /// <summary>Creates ordinary assignments for the selected members of a linked team in one write.</summary>
    Task<IReadOnlyList<ProjectAssignment>> AssignTeamMembersAsync(
        Guid projectId,
        AssignProjectTeamMembers request,
        CancellationToken cancellationToken
    );

    /// <summary>Ends an open assignment without removing its attribution history.</summary>
    Task<ProjectAssignment> EndAssignmentAsync(
        Guid projectId,
        Guid assignmentId,
        EndProjectAssignment request,
        CancellationToken cancellationToken
    );

    /// <summary>Returns projects and configured articles available to the caller's linked Personnel record
    /// for the supplied work date, using inclusive assignment boundaries.</summary>
    Task<IReadOnlyList<Project>> ListMyProjectsForDateAsync(
        DateOnly workDate,
        CancellationToken cancellationToken
    );
}

public sealed class ProjectNotFoundException() : Exception("Project resource was not found.");

public sealed class ProjectValidationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

/// <summary>A producer budget such as the daily expert-invitation limit refused the write.</summary>
public sealed class ProjectLimitExceededException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public sealed class ProjectConflictException() : Exception("Assignment has already ended.");

public sealed class ProjectNameConflictException() : Exception("Project name has changed.");

public sealed class ProjectArticleConflictException() : Exception("Reporting articles changed.");

public sealed class ProjectManagerConflictException() : Exception("Project manager changed.");

public sealed class ProjectReviewerConflictException()
    : Exception("Time-report reviewers changed.");
