using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Umbrine.Access.Persistence;

namespace Umbrine.Access.Operations;

public sealed class OrganizationOperationsDbContext(
    DbContextOptions<OrganizationOperationsDbContext> options
) : DbContext(options)
{
    internal DbSet<OrganizationRow> Organizations => Set<OrganizationRow>();
    internal DbSet<ExpertPublishingDecision> ExpertPublishing => Set<ExpertPublishingDecision>();
    internal DbSet<SupportSessionRecord> SupportSessions => Set<SupportSessionRecord>();

    internal static void Configure(DbContextOptionsBuilder options, string connection) =>
        options.UseNpgsql(
            connection,
            postgres => postgres.MigrationsHistoryTable("__operations_migrations", "access")
        );

    internal static OrganizationOperationsDbContext Create(string connection)
    {
        var options = new DbContextOptionsBuilder<OrganizationOperationsDbContext>();
        Configure(options, connection);
        return new(options.Options);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("access");
        modelBuilder.ApplyConfiguration(new OrganizationConfiguration());
        modelBuilder
            .Entity<OrganizationRow>()
            .ToTable("organizations", "access", table => table.ExcludeFromMigrations());
        modelBuilder.ApplyConfiguration(new ExpertPublishingDecisionConfiguration());
        modelBuilder.ApplyConfiguration(new SupportSessionConfiguration());
        var audit = modelBuilder.ConfigureAudit("access", "operations_history");
        audit.Property(row => row.Details).HasColumnType("jsonb");
        audit
            .HasIndex(row => new
            {
                row.TenantKey,
                row.SubjectType,
                row.SubjectKey,
                row.OccurredAt,
                row.Id,
            })
            .HasDatabaseName("ix_operations_history_subject_timeline");
        audit.HasIndex(row => new
        {
            row.TenantKey,
            row.Action,
            row.OccurredAt,
        });
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        this.ValidateAuditChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}

public sealed class OrganizationOperationsDesignTimeFactory
    : IDesignTimeDbContextFactory<OrganizationOperationsDbContext>
{
    public OrganizationOperationsDbContext CreateDbContext(string[] args) =>
        OrganizationOperationsDbContext.Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );
}
