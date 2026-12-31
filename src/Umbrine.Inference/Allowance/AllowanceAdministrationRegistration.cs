using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Umbrine.Inference.Allowance;

public static class AllowanceAdministrationRegistration
{
    public static IServiceCollection AddAllowanceAdministration(
        this IServiceCollection services,
        string connection
    )
    {
        services.AddDbContext<InferenceUsageDbContext>(options =>
            options.UseNpgsql(connection, pg =>
                pg.MigrationsHistoryTable("__migrations", "inference")
            )
        );
        services.AddDbContext<AllowancePolicyDbContext>(options =>
            AllowancePolicyDbContext.Configure(options, connection)
        );
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAllowanceAdministration, AllowanceAdministration>();
        services.AddScoped<IInferenceRunDirectory, InferenceRunDirectory>();
        return services;
    }
}
