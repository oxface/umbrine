using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Absence;
using Umbrine.Personnel.Affiliations;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Directory;
using Umbrine.Personnel.Onboarding;
using Umbrine.Personnel.Persistence;
using Umbrine.Personnel.Probation;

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
        services.AddSingleton(
            new BusinessPermissionDefinition(PersonnelPermissions.ManageAffiliations)
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(PersonnelPermissions.ManageReportingLines)
        );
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
        services.AddSingleton(new BusinessPermissionDefinition(OnboardingPermissions.Manage));
        services.AddSingleton(
            new BusinessPermissionDefinition(OnboardingPermissions.MaintainPresets)
        );
        services.AddScoped<OnboardingAudit>();
        services.AddScoped<OnboardingManagerResults>();
        services.AddScoped<OnboardingCases>();
        services.AddScoped<IOnboarding>(p => p.GetRequiredService<OnboardingCases>());
        services.AddScoped<IOnboardingInbox>(p => p.GetRequiredService<OnboardingCases>());
        services.AddScoped<People>();
        services.AddScoped<IPeople>(p => p.GetRequiredService<People>());
        services.AddScoped<IConfirmedHireEmployment>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonJobProfiles>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonReportingLines>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonAffiliations>(p => p.GetRequiredService<People>());
        services.AddScoped<IOrganizationStructureRetirementCheck, AffiliationRetirementCheck>();
        services.AddScoped<IPersonJobProfileDirectory, PersonJobProfileDirectory>();
        services.AddScoped<IPersonnelDirectory, PersonnelDirectory>();
        services.AddScoped<IUnitLeadDirectory, UnitLeadDirectory>();
        services.AddScoped<IPersonnelResponsibilities, PersonnelResponsibilities>();
        services.AddScoped<IDirectManagerDirectory, DirectManagerDirectory>();
        return services;
    }
}
