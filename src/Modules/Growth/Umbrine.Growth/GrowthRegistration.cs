using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Framework;
using Umbrine.Growth.Persistence;

namespace Umbrine.Growth;

public static class GrowthRegistration
{
    public static IServiceCollection AddGrowthModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddSingleton(new BusinessPermissionDefinition(GrowthPermissions.ViewFramework));
        services.AddSingleton(
            new BusinessPermissionDefinition(GrowthPermissions.MaintainFramework)
        );
        services.AddDbContext<GrowthDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                postgres =>
                    postgres
                        .MigrationsHistoryTable("__migrations", "growth")
                        .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
            )
        );
        services.AddScoped<FrameworkAuthorization>();
        services.AddScoped<FrameworkAudit>();
        services.AddScoped<ISkills, Skills>();
        services.AddScoped<ISkillTags, SkillTags>();
        services.AddScoped<ITargetProfiles, TargetProfiles>();
        return services;
    }
}
