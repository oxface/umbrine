using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.Growth.Persistence;

public sealed class GrowthDesignTimeFactory : IDesignTimeDbContextFactory<GrowthDbContext>
{
    public GrowthDbContext CreateDbContext(string[] args) =>
        Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );

    internal static GrowthDbContext Create(string connectionString) =>
        new(
            new DbContextOptionsBuilder<GrowthDbContext>()
                .UseNpgsql(
                    connectionString,
                    postgres => postgres.MigrationsHistoryTable("__migrations", "growth")
                )
                .Options,
            new SetupTenancy()
        );

    private sealed class SetupTenancy : ITenantContextAccessor
    {
        public TenantContext Current => TenantContext.Tenantless();
    }
}
