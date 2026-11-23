using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Persistence;

namespace Umbrine.TimeReporting;

public static class TimeReportingRegistration
{
    public static IServiceCollection AddTimeReportingModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddDbContext<TimeReportingDbContext>(options =>
            options.UseTimeReportingDatabase(connectionString)
        );
        services.AddScoped<ITimeReporting, TimeReportingOperations>();
        return services;
    }

    internal static DbContextOptionsBuilder UseTimeReportingDatabase(
        this DbContextOptionsBuilder options,
        string connectionString
    ) =>
        options.UseNpgsql(
            connectionString,
            postgres =>
                postgres.MigrationsHistoryTable("__migrations", TimeReportingDbContext.Schema)
        );
}
