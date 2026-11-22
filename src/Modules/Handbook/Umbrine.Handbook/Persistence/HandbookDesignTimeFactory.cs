using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.Handbook.Persistence;

public sealed class HandbookDesignTimeFactory : IDesignTimeDbContextFactory<HandbookDbContext>
{
    public HandbookDbContext CreateDbContext(string[] args) =>
        Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );

    internal static HandbookDbContext Create(string connectionString)
    {
        var options = new DbContextOptionsBuilder<HandbookDbContext>();
        options.UseHandbookDatabase(connectionString);
        return new(options.Options, new SetupTenancy());
    }

    private sealed class SetupTenancy : ITenantContextAccessor
    {
        public TenantContext Current => TenantContext.Tenantless();
    }
}
