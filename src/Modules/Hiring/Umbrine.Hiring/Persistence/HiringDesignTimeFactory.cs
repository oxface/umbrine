using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.Hiring.Persistence;

public sealed class HiringDesignTimeFactory : IDesignTimeDbContextFactory<HiringDbContext>
{
    public HiringDbContext CreateDbContext(string[] args) =>
        Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );

    internal static HiringDbContext Create(string connectionString) =>
        new(
            new DbContextOptionsBuilder<HiringDbContext>()
                .UseNpgsql(
                    connectionString,
                    postgres => postgres.MigrationsHistoryTable("__migrations", "hiring")
                )
                .Options,
            new SetupTenancy()
        );

    private sealed class SetupTenancy : ITenantContextAccessor
    {
        public TenantContext Current => TenantContext.Tenantless();
    }
}
