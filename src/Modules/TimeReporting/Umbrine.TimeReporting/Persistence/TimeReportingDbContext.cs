using Gloaming.Persistence.EntityFrameworkCore;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Umbrine.TimeReporting.Persistence;

public sealed class TimeReportingDbContext(
    DbContextOptions<TimeReportingDbContext> options,
    ITenantContextAccessor tenants
) : DbContext(options)
{
    internal const string Schema = "time_reporting";
    internal Guid OrganizationId => Guid.Parse(tenants.Current.RequireTenant().Value);

    internal DbSet<TimeEntryRecord> Entries => Set<TimeEntryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new TimeEntryConfiguration());
        modelBuilder.ApplyConfiguration(new TimeEntryHistoryConfiguration());

        modelBuilder
            .Entity<TimeEntryRecord>()
            .HasTenantOwnership(
                entry => entry.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<TimeEntryHistoryRecord>()
            .HasTenantOwnership(
                entry => entry.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            );
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        this.ValidateTenantChanges(() => OrganizationId);
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        this.ValidateTenantChanges(() => OrganizationId);
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
