using Gloaming.Messaging.EntityFrameworkCore;
using Gloaming.Messaging.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

public static class AccessRegistration
{
    public static IServiceCollection AddAccessModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddAccessPersistence(connectionString);
        services.AddScoped<AccessAuthorization>();
        services.AddScoped<IAccountDirectory, AccountDirectory>();
        services.AddScoped<IOrganizationInvitations, OrganizationInvitations>();
        services.AddScoped<IOrganizationAccess, OrganizationAccess>();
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
