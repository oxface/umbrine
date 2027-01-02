using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.AssignmentRequests;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Catalogue;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.ExpertRequests;
using Umbrine.Projects.Imports;
using Umbrine.Projects.Persistence;
using Umbrine.Projects.Teams;

namespace Umbrine.Projects;

public static class ProjectsRegistration
{
    public static IServiceCollection AddProjectsModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddSingleton(new BusinessPermissionDefinition(ProjectPermissions.ManageCatalogue));
        services.AddSingleton(
            new BusinessPermissionDefinition(ProjectPermissions.ManageAssignments)
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(ProjectPermissions.ManageExpertRequests)
        );
        services.AddDbContext<ProjectsDbContext>(options =>
            options.UseProjectsDatabase(connectionString)
        );
        services.AddTenantOwnershipSaveGuard<ProjectsDbContext>();
        services.AddAuditSaveGuard<ProjectsDbContext>();
        services.AddPostgresTenantRls<ProjectsDbContext>(RlsScope.TransactionOrConnection);
        services.AddScoped<ProjectHistory>();
        services.AddScoped<
            IOrganizationStructureRetirementCheck,
            DepartmentOwnershipRetirementCheck
        >();
        services.AddScoped<IProjectCatalogue, ProjectCatalogueOperations>();
        services.AddScoped<IProjectBaselineImport, ProjectImportOperations>();
        services.AddScoped<IProjectLifecycle, ProjectCatalogueOperations>();
        services.AddScoped<ProjectTimeReportingDirectory>();
        services.AddScoped<IProjectTimeReportingDirectory>(provider =>
            provider.GetRequiredService<ProjectTimeReportingDirectory>()
        );
        services.AddScoped<IOffboardingProjectHandover>(provider =>
            provider.GetRequiredService<ProjectTimeReportingDirectory>()
        );
        services.AddScoped<ILeaveProjectManagerDirectory, ProjectLeaveManagerDirectory>();
        services.AddScoped<ProjectAssignmentOperations>();
        services
            .AddOptions<AssignmentRequestLimits>()
            .Validate(
                limits => limits.MaxDaysAhead > 0 && limits.MaxPendingPerPerson > 0,
                "Assignment request limits must be positive."
            )
            .ValidateOnStart();
        services.AddScoped<IProjectAssignmentRequests, ProjectAssignmentRequestOperations>();
        services.AddScoped<IProjectAssignments>(provider =>
            provider.GetRequiredService<ProjectAssignmentOperations>()
        );
        services.AddScoped<ExpertRequestOperations>();
        services.AddScoped<IWorkflowNoticeSource, ExpertNotices>();
        services.AddScoped<IWorkflowNoticeSource, AssignmentRequestNotices>();
        services.AddScoped<IExpertRequests>(provider =>
            provider.GetRequiredService<ExpertRequestOperations>()
        );
        services.AddScoped<IExpertInvitations>(provider =>
            provider.GetRequiredService<ExpertRequestOperations>()
        );
        services.AddScoped<IExpertOpportunities>(provider =>
            provider.GetRequiredService<ExpertRequestOperations>()
        );
        services.AddScoped<IProjectTeams, ProjectTeamOperations>();
        return services;
    }

    internal static DbContextOptionsBuilder UseProjectsDatabase(
        this DbContextOptionsBuilder options,
        string connectionString
    ) =>
        options.UseNpgsql(connectionString, postgres =>
            postgres.MigrationsHistoryTable("__migrations", ProjectsDbContext.Schema)
        );
}
