using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Catalogue;
using Umbrine.Projects.Contracts;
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
        services.AddDbContext<ProjectsDbContext>(options =>
            options.UseProjectsDatabase(connectionString)
        );
        services.AddScoped<ProjectHistory>();
        services.AddScoped<
            IOrganizationStructureRetirementCheck,
            DepartmentOwnershipRetirementCheck
        >();
        services.AddScoped<IProjectCatalogue, ProjectCatalogueOperations>();
        services.AddScoped<ProjectTimeReportingDirectory>();
        services.AddScoped<IProjectTimeReportingDirectory>(provider =>
            provider.GetRequiredService<ProjectTimeReportingDirectory>()
        );
        services.AddScoped<IOffboardingProjectHandover>(provider =>
            provider.GetRequiredService<ProjectTimeReportingDirectory>()
        );
        services.AddScoped<IProjectAssignments, ProjectAssignmentOperations>();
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
