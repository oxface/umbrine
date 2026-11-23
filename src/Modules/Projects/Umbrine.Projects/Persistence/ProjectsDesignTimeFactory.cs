using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.Projects.Persistence;

public sealed class ProjectsDesignTimeFactory : IDesignTimeDbContextFactory<ProjectsDbContext>
{
    public ProjectsDbContext CreateDbContext(string[] args) =>
        Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );

    internal static ProjectsDbContext Create(string connectionString)
    {
        var options = new DbContextOptionsBuilder<ProjectsDbContext>();
        options.UseProjectsDatabase(connectionString);
        return new(options.Options, new SetupTenancy());
    }

    private sealed class SetupTenancy : ITenantContextAccessor
    {
        public TenantContext Current => TenantContext.Tenantless();
    }
}
