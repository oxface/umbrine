using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Catalogue;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.ExpertRequests;
using Umbrine.Projects.Persistence;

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
        services.AddScoped<ProjectHistory>();
        services.AddScoped<ILeaveProjectManagerDirectory, ProjectLeaveManagerDirectory>();
        services.AddScoped<IProjectCatalogue, ProjectCatalogueOperations>();
        services.AddScoped<IProjectTimeReportingDirectory, ProjectTimeReportingDirectory>();
        services.AddScoped<ProjectAssignmentOperations>();
        services.AddScoped<IProjectAssignments>(provider =>
            provider.GetRequiredService<ProjectAssignmentOperations>()
        );
        services.AddScoped<ExpertRequestOperations>();
        services.AddScoped<IExpertRequests>(provider =>
            provider.GetRequiredService<ExpertRequestOperations>()
        );
        services.AddScoped<IExpertInvitations>(provider =>
            provider.GetRequiredService<ExpertRequestOperations>()
        );
        services.AddScoped<IExpertOpportunities>(provider =>
            provider.GetRequiredService<ExpertRequestOperations>()
        );
        return services;
    }

    internal static DbContextOptionsBuilder UseProjectsDatabase(
        this DbContextOptionsBuilder options,
        string connectionString
    ) =>
        options.UseNpgsql(
            connectionString,
            postgres => postgres.MigrationsHistoryTable("__migrations", ProjectsDbContext.Schema)
        );
}
