using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Absence;
using Umbrine.Personnel.Affiliations;
using Umbrine.Personnel.Checklists;
using Umbrine.Personnel.Checklists.Drafting;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Directory;
using Umbrine.Personnel.Notifications;
using Umbrine.Personnel.Onboarding;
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
        services.AddSingleton(
            new BusinessPermissionDefinition(EmploymentCorrectionPermissions.Approve)
        );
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
        services.AddSingleton(
            new BusinessPermissionDefinition(AbsencePermissions.ViewAvailability)
        );
        services.AddScoped<PersonnelAbsences>();
        services.AddScoped<IPersonnelAbsences>(provider =>
            provider.GetRequiredService<PersonnelAbsences>()
        );
        services.AddScoped<ILeaveInbox>(provider =>
            provider.GetRequiredService<PersonnelAbsences>()
        );
        services.AddScoped<WorkflowNotificationReceipts>();
        services.AddScoped<LeaveNotifications>();
        services.AddScoped<IMyLeaveNotifications>(provider =>
            provider.GetRequiredService<LeaveNotifications>()
        );
        services.AddScoped<ILeaveNotificationEmailDelivery>(provider =>
            provider.GetRequiredService<LeaveNotifications>()
        );
        services.AddScoped<IAbsenceReportingSource, AbsenceReportingSource>();
        services.AddScoped<Probations>();
        services.AddScoped<IProbations>(provider => provider.GetRequiredService<Probations>());
        services.AddScoped<ProbationNotifications>();
        services.AddScoped<IMyProbationNotifications>(provider =>
            provider.GetRequiredService<ProbationNotifications>()
        );
        services.AddScoped<IProbationNotificationEmailDelivery>(provider =>
            provider.GetRequiredService<ProbationNotifications>()
        );
        services.AddDbContext<PersonnelDbContext>(options =>
            options.UseNpgsql(connectionString, postgres =>
                postgres.MigrationsHistoryTable("__migrations", "personnel")
            )
        );
        services.AddTenantOwnershipSaveGuard<PersonnelDbContext>();
        services.AddAuditSaveGuard<PersonnelDbContext>();
        services.AddPostgresTenantRls<PersonnelDbContext>(RlsScope.TransactionOrConnection);
        services.AddSingleton(
            new BusinessPermissionDefinition(PersonnelPermissions.AssignJobProfile)
        );
        services.AddSingleton(new BusinessPermissionDefinition(OnboardingPermissions.Manage));
        services.AddSingleton(
            new BusinessPermissionDefinition(OnboardingPermissions.MaintainPresets)
        );
        services.AddScoped<ChecklistAudit>();
        services.AddScoped<ChecklistNotifications>();
        services.AddScoped<IMyChecklistNotifications>(provider =>
            provider.GetRequiredService<ChecklistNotifications>()
        );
        services.AddScoped<IChecklistNotificationEmailDelivery>(provider =>
            provider.GetRequiredService<ChecklistNotifications>()
        );
        services.AddScoped<OffboardingHandoverReader>();
        services.AddScoped<IChecklistDraftAssistant, ChecklistDraftAssistant>();
        services.AddScoped<OnboardingManagerResults>();
        services.AddKeyedScoped<ChecklistCases>(ChecklistPurpose.Onboarding, CreateChecklists);
        services.AddKeyedScoped<ChecklistCases>(ChecklistPurpose.Offboarding, CreateChecklists);
        services.AddScoped<IOnboarding>(p =>
            p.GetRequiredKeyedService<ChecklistCases>(ChecklistPurpose.Onboarding)
        );
        services.AddScoped<IOnboardingInbox>(p =>
            p.GetRequiredKeyedService<ChecklistCases>(ChecklistPurpose.Onboarding)
        );
        services.AddScoped<IOffboarding>(p =>
            p.GetRequiredKeyedService<ChecklistCases>(ChecklistPurpose.Offboarding)
        );
        services.AddScoped<IOffboardingInbox>(p =>
            p.GetRequiredKeyedService<ChecklistCases>(ChecklistPurpose.Offboarding)
        );
        services.AddScoped<People>();
        services.AddSingleton(new BusinessPermissionDefinition(OffboardingPermissions.Manage));
        services.AddSingleton(
            new BusinessPermissionDefinition(OffboardingPermissions.MaintainPresets)
        );
        services.AddScoped<IPeople>(p => p.GetRequiredService<People>());
        services.AddScoped<IPeopleExport, PeopleExport>();
        services.AddScoped<IPersonnelBaselineImport>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonnelEmploymentImport>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonEmployment>(p => p.GetRequiredService<People>());
        services.AddScoped<IConfirmedHireEmployment>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonJobProfiles>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonReportingLines>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonAffiliations>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonnelAffiliationImport>(p => p.GetRequiredService<People>());
        services.AddScoped<IPersonnelManagerImport>(p => p.GetRequiredService<People>());
        services.AddScoped<IOrganizationStructureRetirementCheck, AffiliationRetirementCheck>();
        services.AddScoped<IPersonJobProfileDirectory, PersonJobProfileDirectory>();
        services.AddScoped<IPersonnelDirectory, PersonnelDirectory>();
        services.AddScoped<IPersonnelLocationDirectory, PersonnelLocationDirectory>();
        services.AddScoped<IImportedPersonnelProfiles, PersonnelDirectory>();
        services.AddScoped<IPersonnelEmploymentDates, PersonnelDirectory>();
        services.AddScoped<TechnologyExperienceService>();
        services.AddScoped<IMyTechnologyExperience>(provider =>
            provider.GetRequiredService<TechnologyExperienceService>()
        );
        services.AddScoped<ITechnologyExperienceDirectory>(provider =>
            provider.GetRequiredService<TechnologyExperienceService>()
        );
        services.AddScoped<IUnitLeadDirectory, UnitLeadDirectory>();
        services.AddScoped<IPersonnelResponsibilities, PersonnelResponsibilities>();
        services.AddScoped<IDirectManagerDirectory, DirectManagerDirectory>();
        return services;
    }

    private static ChecklistCases CreateChecklists(IServiceProvider services, object? key) =>
        ActivatorUtilities.CreateInstance<ChecklistCases>(services, (ChecklistPurpose)key!);
}
