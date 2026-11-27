using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.Access.Availability;

public sealed class OrganizationAvailabilityDesignTimeFactory
    : IDesignTimeDbContextFactory<OrganizationAvailabilityDbContext>
{
    public OrganizationAvailabilityDbContext CreateDbContext(string[] args) =>
        OrganizationAvailabilityDbContext.Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );
}
