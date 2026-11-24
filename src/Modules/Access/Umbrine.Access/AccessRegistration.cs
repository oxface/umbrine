using Gloaming.Messaging.EntityFrameworkCore;
using Gloaming.Messaging.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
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
        services.AddAccessPersistence(connectionString);
        services.AddScoped<IOrganizationOperationsDirectory, OrganizationOperationsDirectory>();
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
        services.AddScoped<IOrganizationInvitations, OrganizationInvitations>();
        services.AddScoped<IOrganizationAccess, OrganizationAccess>();
        services.AddScoped<OrganizationStructureOperations>();
        services.AddScoped<IOrganizationStructure>(p =>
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
            options.UseNpgsql(
                connectionString,
                postgres => postgres.MigrationsHistoryTable("__migrations", "access")
            )
        );
        services.AddSingleton(TimeProvider.System);
        return services;
    }

    public static IServiceCollection AddAccessDelivery(
        this IServiceCollection services,
        string connectionString,
        TimeSpan? retryDelay = null
    )
    {
        services.AddAccessPersistence(connectionString);
        services.AddPostgresOutboxDispatcher<AccessDbContext, InvitationEmailPublisher>(
            new OutboxDispatchOptions(
                TimeSpan.FromSeconds(30),
                retryDelay ?? TimeSpan.FromSeconds(5)
            )
        );
        return services;
    }
}
