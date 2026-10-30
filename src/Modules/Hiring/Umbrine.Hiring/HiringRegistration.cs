using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.OpeningTypes;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring;

public static class HiringRegistration
{
    public static IServiceCollection AddHiringModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddSingleton(new BusinessPermissionDefinition(HiringPermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(HiringPermissions.Maintain));
        services.AddSingleton(new BusinessPermissionDefinition(OpeningTypePermissions.View));
        services.AddSingleton(new BusinessPermissionDefinition(OpeningTypePermissions.Maintain));
        services.AddScoped<IOpeningTypesService, OpeningTypesService>();
        services.AddDbContext<HiringDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                postgres => postgres.MigrationsHistoryTable("__migrations", "hiring")
            )
        );
        services.AddScoped<HiringAccess>();
        services.AddScoped<CriterionWorkflowRunner>();
        services.AddScoped<CriterionDefaults>();
        services.AddScoped<ICriterionDefaults>(sp => sp.GetRequiredService<CriterionDefaults>());
        services.AddScoped<CriteriaService>();
        services.AddScoped<ICriteriaService>(sp => sp.GetRequiredService<CriteriaService>());
        services.AddScoped<ICriterionConversations, CriterionConversations>();
        return services;
    }
}
