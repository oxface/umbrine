using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.Personnel.Persistence;

public sealed class PersonnelDesignTimeFactory : IDesignTimeDbContextFactory<PersonnelDbContext>
{
    public PersonnelDbContext CreateDbContext(string[] args) =>
        Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );

    internal static PersonnelDbContext Create(string connectionString) =>
        new(
            new DbContextOptionsBuilder<PersonnelDbContext>()
                .UseNpgsql(
                    connectionString,
                    postgres => postgres.MigrationsHistoryTable("__migrations", "personnel")
                )
                .Options,
            new SetupTenancy()
        );

    private sealed class SetupTenancy : ITenantContextAccessor
    {
        public TenantContext Current => TenantContext.Tenantless();
    }
}
