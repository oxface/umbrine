using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Umbrine.Inference.Allowance;

/// <summary>Staff funding ledger: allowance policy edits and their workforce-only audit history.</summary>
/// <remarks>Only the workforce login is granted this history, so customer-origin audit rows cannot
/// enter the staff timeline. Limits and usage are owned and migrated by <see cref="InferenceUsageDbContext"/>.</remarks>
public sealed class AllowancePolicyDbContext(DbContextOptions<AllowancePolicyDbContext> options)
    : DbContext(options)
{
    internal DbSet<InferenceLimitRow> Limits => Set<InferenceLimitRow>();

    internal DbSet<InferenceUsageRow> Usage => Set<InferenceUsageRow>();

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

    internal static void Configure(DbContextOptionsBuilder options, string connection) =>
        options.UseNpgsql(connection, postgres =>
            postgres.MigrationsHistoryTable("__allowance_migrations", "inference")
        );

    internal static AllowancePolicyDbContext Create(string connection)
    {
        var options = new DbContextOptionsBuilder<AllowancePolicyDbContext>();
        Configure(options, connection);
        return new(options.Options);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new InferenceLimitConfiguration());
        modelBuilder
            .Entity<InferenceLimitRow>()
            .ToTable("limits", "inference", table => table.ExcludeFromMigrations());
        modelBuilder.ApplyConfiguration(new InferenceUsageConfiguration());
        modelBuilder
            .Entity<InferenceUsageRow>()
            .ToTable("usage", "inference", table => table.ExcludeFromMigrations());

        var audit = modelBuilder.ConfigureAudit("inference", "allowance_history");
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
            .HasDatabaseName("ix_allowance_history_timeline");
    }
}

public sealed class AllowancePolicyDesignTimeFactory
    : IDesignTimeDbContextFactory<AllowancePolicyDbContext>
{
    public AllowancePolicyDbContext CreateDbContext(string[] args) =>
        AllowancePolicyDbContext.Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );
}
