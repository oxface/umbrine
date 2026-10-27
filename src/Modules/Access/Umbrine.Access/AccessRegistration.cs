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
        services.AddDbContextFactory<AccessDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                postgres => postgres.MigrationsHistoryTable("__migrations", "access")
            )
        );
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAccountDirectory, AccountDirectory>();
        services.AddScoped<IOrganizationAccess, OrganizationAccess>();
        return services;
    }
}
