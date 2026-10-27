using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.Access.Persistence;

public sealed class AccessDesignTimeFactory : IDesignTimeDbContextFactory<AccessDbContext>
{
    public AccessDbContext CreateDbContext(string[] args) =>
        new(
            new DbContextOptionsBuilder<AccessDbContext>()
                .UseNpgsql(
                    Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                        ?? "Host=localhost;Database=umbrine;Username=design-time",
                    postgres => postgres.MigrationsHistoryTable("__migrations", "access")
                )
                .Options
        );
}
