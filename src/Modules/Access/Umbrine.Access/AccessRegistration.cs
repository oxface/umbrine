using Gloaming.Messaging.EntityFrameworkCore;
using Gloaming.Messaging.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Availability;
using Umbrine.Access.Contracts;
using Umbrine.Access.Operations;
using Umbrine.Access.Persistence;
using Umbrine.Access.Structure;

namespace Umbrine.Access;

public static class AccessRegistration
{
    public static IServiceCollection AddAccessOperations(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddDbContextFactory<OrganizationAvailabilityDbContext>(options =>
            OrganizationAvailabilityDbContext.ConfigureOptions(options, connectionString)
        );
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<
            IOrganizationAvailabilityAdministration,
            OrganizationAvailabilityAdministration
        >();
        services.AddScoped<IOrganizationOperationsDirectory, OrganizationOperationsDirectory>();
        AddOperationsPersistence(services, connectionString);
        services.AddScoped<IExpertPublishingAdministration, ExpertPublishingAdministration>();
        services.AddScoped<ISupportOperations, SupportOperations>();
        return services;
    }

    public static IServiceCollection AddAccessModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddAccessPersistence(connectionString);
        services
            .AddOptions<BusinessPermissionCatalog>()
            .Configure<IEnumerable<BusinessPermissionDefinition>>(
                (catalog, definitions) => catalog.Definitions = definitions.ToArray()
            )
            .Validate(
                catalog =>
                    catalog.Definitions.All(definition =>
                        !string.IsNullOrWhiteSpace(definition.Key)
                    ),
                "Module permissions require a nonempty key."
            )
            .Validate(
                catalog =>
                    catalog
                        .Definitions.Select(definition => definition.Key)
                        .Distinct(StringComparer.Ordinal)
                        .Count() == catalog.Definitions.Length,
                "Module permission keys must be unique across the selected modules."
            )
            .ValidateOnStart();
        services.AddScoped<AccessAuthorization>();
        services.AddScoped<IBusinessPermissions, BusinessPermissions>();
        services.AddScoped<IBusinessResponsibilityReadiness, BusinessPermissions>();
        services.AddScoped<IBusinessRoles, BusinessRoles>();
        services.AddScoped<IAccountDirectory, AccountDirectory>();
        services.AddSingleton<ICustomerSessions, CustomerSessions>();
        services.AddScoped<INotificationAudience, NotificationAudience>();
        services.AddScoped<IWorkflowNoticeReceipts, WorkflowNoticeReceipts>();
        services.AddScoped<IWorkflowEmailPreferences, WorkflowEmailPreferences>();
        services
            .AddOptions<AccessWriteLimits>()
            .Validate(
                limits =>
                    limits.OrganizationChangesPerAccount > 0
                    && limits.InvitationsPerOrganization > 0,
                "Access write limits must be positive."
            )
            .ValidateOnStart();
        services
            .AddOptions<WorkingCalendarLimits>()
            .Validate(
                limits =>
                    limits.HolidaysPerList > 0
                    && limits.HolidaysPerOrganization >= limits.HolidaysPerList,
                "Working calendar limits must be positive, and the organization limit must allow a full holiday list."
            )
            .ValidateOnStart();
        services.AddScoped<IOrganizationInvitations, OrganizationInvitations>();
        services.AddScoped<IOrganizationAccess, OrganizationAccess>();
        AddOperationsPersistence(services, connectionString);
        services.AddScoped<IExpertPublishingAccess, ExpertPublishingAccess>();
        services.AddScoped<ISupportAuthorization, SupportAuthorization>();
        services.AddSingleton(new BusinessPermissionDefinition(SupportPermissions.Approve));
        services.AddScoped<OrganizationStructureOperations>();
        services.AddScoped<IOrganizationStructure>(p =>
            p.GetRequiredService<OrganizationStructureOperations>()
        );
        services.AddScoped<IOrganizationStructureBaselineImport>(p =>
            p.GetRequiredService<OrganizationStructureOperations>()
        );
        services.AddScoped<IImportedStructureDefinitions>(p =>
            p.GetRequiredService<OrganizationStructureOperations>()
        );
        services.AddScoped<IOrganizationUnitLeads>(p =>
            p.GetRequiredService<OrganizationStructureOperations>()
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(OrganizationStructurePermissions.Manage)
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(OrganizationStructurePermissions.AssignUnitLeads)
        );
        services.AddScoped<IOrganizationMemberDirectory, OrganizationMemberDirectory>();
        return services;
    }

    public static IServiceCollection AddAccessPersistence(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddDbContextFactory<AccessDbContext>(options =>
            options.UseNpgsql(connectionString, postgres =>
                postgres.MigrationsHistoryTable("__migrations", "access")
            )
        );
        services.AddSingleton(TimeProvider.System);
        return services;
    }

    private static void AddOperationsPersistence(
        IServiceCollection services,
        string connectionString
    ) =>
        services.AddDbContextFactory<OrganizationOperationsDbContext>(options =>
            OrganizationOperationsDbContext.Configure(options, connectionString)
        );

    /// <summary>
    /// Registers the invitation outbox dispatcher. Ordinary sender failures retry after
    /// <paramref name="retryDelay"/>; invitations withheld for a suspended organization back off from
    /// <paramref name="withheldRetryDelay"/> (default one minute), doubling to at most one hour.
    /// </summary>
    public static IServiceCollection AddAccessDelivery(
        this IServiceCollection services,
        string connectionString,
        TimeSpan? retryDelay = null,
        TimeSpan? withheldRetryDelay = null
    )
    {
        var failureDelay = retryDelay ?? TimeSpan.FromSeconds(5);
        services.AddAccessPersistence(connectionString);
        services.AddPostgresOutboxDispatcher<AccessDbContext, InvitationEmailPublisher>(
            new OutboxDispatchOptions(TimeSpan.FromSeconds(30), failureDelay)
        );
        services.AddSingleton(
            new InvitationDeliveryRetry(failureDelay, withheldRetryDelay ?? TimeSpan.FromMinutes(1))
        );
        services.AddOutboxFailurePolicy<AccessDbContext, InvitationDeliveryFailurePolicy>();
        return services;
    }
}
