using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Handbook.Contracts;
using Umbrine.Handbook.Pages;
using Umbrine.Handbook.Persistence;

namespace Umbrine.Handbook;

public static class HandbookRegistration
{
    public static IServiceCollection AddHandbookModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddSingleton(new BusinessPermissionDefinition(HandbookPermissions.ManageDrafts));
        services.AddSingleton(new BusinessPermissionDefinition(HandbookPermissions.Publish));
        services.AddDbContext<HandbookDbContext>(options =>
            options.UseHandbookDatabase(connectionString)
        );
        services.AddScoped<IHandbookReader, HandbookReader>();
        services.AddScoped<IHandbookAuthoring, HandbookAuthoring>();
        return services;
    }

    internal static DbContextOptionsBuilder UseHandbookDatabase(
        this DbContextOptionsBuilder options,
        string connectionString
    ) =>
        options.UseNpgsql(
            connectionString,
            postgres => postgres.MigrationsHistoryTable("__migrations", HandbookDbContext.Schema)
        );
}
