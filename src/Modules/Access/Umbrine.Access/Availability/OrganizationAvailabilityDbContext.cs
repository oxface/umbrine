using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Persistence;

namespace Umbrine.Access.Availability;

// Operator audit and admission controls have narrower grants than the customer Access registry.
public sealed class OrganizationAvailabilityDbContext(
    DbContextOptions<OrganizationAvailabilityDbContext> options
) : DbContext(options)
{
    internal DbSet<OrganizationRow> Organizations => Set<OrganizationRow>();
    internal DbSet<OrganizationAvailability> Availability => Set<OrganizationAvailability>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        this.ValidateAuditChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        this.ValidateAuditChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    internal static void ConfigureOptions(DbContextOptionsBuilder options, string connection) =>
        options.UseNpgsql(
            connection,
            postgres => postgres.MigrationsHistoryTable("__availability_migrations", "access")
        );

    internal static OrganizationAvailabilityDbContext Create(string connection)
    {
        var options = new DbContextOptionsBuilder<OrganizationAvailabilityDbContext>();
        ConfigureOptions(options, connection);
        return new(options.Options);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new OrganizationConfiguration());
        modelBuilder
            .Entity<OrganizationRow>()
            .ToTable("organizations", "access", table => table.ExcludeFromMigrations());
        modelBuilder.ApplyConfiguration(new OrganizationAvailabilityConfiguration());
        var audit = modelBuilder.ConfigureAudit("access", "organization_availability_history");
        audit.Property(x => x.Details).HasColumnType("jsonb");
        audit
            .HasIndex(x => new
            {
                x.TenantKey,
                x.SubjectType,
                x.SubjectKey,
                x.OccurredAt,
                x.Id,
            })
            .HasDatabaseName("ix_organization_availability_history_timeline");
    }
}
