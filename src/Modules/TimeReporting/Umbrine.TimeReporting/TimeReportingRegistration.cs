using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.TimeReporting.Contracts;
using Umbrine.TimeReporting.Drafting;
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
        services.AddSingleton(
            new BusinessPermissionDefinition(TimeReportingPermissions.ManageSettings)
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(TimeReportingPermissions.ViewCoverage)
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(TimeReportingPermissions.CloseMonths)
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(TimeReportingPermissions.ApproveAbsenceAdjustments)
        );
        services
            .AddOptions<OvertimeRequestLimits>()
            .Validate(
                limits => limits.MaxPendingAdvancePerPerson > 0,
                "Overtime request limits must be positive."
            )
            .ValidateOnStart();
        services.AddScoped<TimeReportingOperations>();
        services.AddScoped<IWorkflowNoticeSource>(provider =>
            provider.GetRequiredService<TimeReportingOperations>()
        );
        services.AddScoped<IAbsenceReconciliation>(provider =>
            provider.GetRequiredService<TimeReportingOperations>()
        );
        services.AddScoped<ITimeReporting>(provider =>
            provider.GetRequiredService<TimeReportingOperations>()
        );
        services.AddScoped<ITimeReportingCoverage>(provider =>
            provider.GetRequiredService<TimeReportingOperations>()
        );
        services.AddScoped<IReportingMonthClosure>(provider =>
            provider.GetRequiredService<TimeReportingOperations>()
        );
        services.AddScoped<IOpenReportingMonths, OpenReportingMonths>();
        services.AddScoped<ITimeEntryDrafting, TimeEntryDrafting>();
        services.AddScoped<ITimeReportingSettings, ReportingSettingsOperations>();
        services.AddScoped<AbsenceReporting>();
        services.AddScoped<AbsenceReportingWriter>();
        return services;
    }

    internal static DbContextOptionsBuilder UseTimeReportingDatabase(
        this DbContextOptionsBuilder options,
        string connectionString
    ) =>
        options.UseNpgsql(connectionString, postgres =>
            postgres.MigrationsHistoryTable("__migrations", TimeReportingDbContext.Schema)
        );
}
