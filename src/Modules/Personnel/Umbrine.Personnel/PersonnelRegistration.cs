using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Absence;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Directory;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.Probation;
using Umbrine.Personnel.Technology;

namespace Umbrine.Personnel;

public static class PersonnelRegistration
{
    public static IServiceCollection AddPersonnelModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddSingleton(new BusinessPermissionDefinition(PersonnelPermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(PersonnelPermissions.Manage));
        services.AddSingleton(new BusinessPermissionDefinition(PersonnelPermissions.LinkAccounts));
        services.AddSingleton(new BusinessPermissionDefinition(PersonnelPermissions.AssignHr));
        foreach (
            var permission in new[]
            {
                ProbationPermissions.MaintainPresets,
                ProbationPermissions.Prepare,
                ProbationPermissions.Decide,
                ProbationPermissions.Extend,
                ProbationPermissions.Cancel,
            }
        )
            services.AddSingleton(new BusinessPermissionDefinition(permission));

        services.AddSingleton(new BusinessPermissionDefinition(AbsencePermissions.Approve));
        services.AddSingleton(new BusinessPermissionDefinition(AbsencePermissions.Coordinate));
        services.AddScoped<IPersonnelAbsences, PersonnelAbsences>();
        services.AddScoped<ILeaveInbox, PersonnelAbsences>();
        services.AddScoped<IAbsenceReportingSource, AbsenceReportingSource>();
        services.AddScoped<IProbations, Probations>();
        services.AddDbContext<PersonnelDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                postgres => postgres.MigrationsHistoryTable("__migrations", "personnel")
            )
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(PersonnelPermissions.AssignJobProfile)
        );
        services.AddScoped<People>();
        services.AddScoped<IPeople>(p => p.GetRequiredService<People>());
        services.AddScoped<IConfirmedHireEmployment>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonJobProfiles>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonJobProfileDirectory, PersonJobProfileDirectory>();
        services.AddScoped<IPersonnelDirectory, PersonnelDirectory>();
        services.AddScoped<TechnologyExperienceService>();
        services.AddScoped<IMyTechnologyExperience>(provider =>
            provider.GetRequiredService<TechnologyExperienceService>()
        );
        services.AddScoped<ITechnologyExperienceDirectory>(provider =>
            provider.GetRequiredService<TechnologyExperienceService>()
        );
        services.AddScoped<IUnitLeadDirectory, UnitLeadDirectory>();
        services.AddScoped<IPersonnelResponsibilities, PersonnelResponsibilities>();
        return services;
    }
}
