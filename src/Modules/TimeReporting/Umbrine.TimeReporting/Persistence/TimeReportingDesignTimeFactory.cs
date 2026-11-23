using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.TimeReporting.Persistence;

public sealed class TimeReportingDesignTimeFactory
    : IDesignTimeDbContextFactory<TimeReportingDbContext>
{
    public TimeReportingDbContext CreateDbContext(string[] args) =>
        Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );

    internal static TimeReportingDbContext Create(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TimeReportingDbContext>();
        options.UseTimeReportingDatabase(connectionString);
        return new(options.Options, new SetupTenancy());
    }

    private sealed class SetupTenancy : ITenantContextAccessor
    {
        public TenantContext Current => TenantContext.Tenantless();
    }
}
