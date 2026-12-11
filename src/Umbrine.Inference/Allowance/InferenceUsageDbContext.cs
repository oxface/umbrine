using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql;

namespace Umbrine.Inference.Allowance;

// Internal installation accounting has explicit scope keys, independent of business tenancy.
// No customer endpoint reads another organization's usage. Its audit table records only
// customer-origin organization preference changes; staff funding history is in AllowancePolicyDbContext.
public sealed class InferenceUsageDbContext(DbContextOptions<InferenceUsageDbContext> options)
    : DbContext(options)
{
    internal DbSet<InferenceUsageRow> Usage => Set<InferenceUsageRow>();

    internal DbSet<InferenceLimitRow> Limits => Set<InferenceLimitRow>();

    internal DbSet<OrganizationInferenceSetting> OrganizationSettings =>
        Set<OrganizationInferenceSetting>();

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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new InferenceUsageConfiguration());
        modelBuilder.ApplyConfiguration(new InferenceRunConfiguration());
        modelBuilder.ApplyConfiguration(new InferenceLimitConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationInferenceSettingConfiguration());
        var audit = modelBuilder.ConfigureAudit("inference", "organization_setting_history");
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
            .HasDatabaseName("ix_organization_setting_history_timeline");
    }
}

internal sealed class InferenceUsageRow
{
    public string Scope { get; set; } = "";
    public string Month { get; set; } = "";
    public int Calls { get; set; }
    public long Tokens { get; set; }
}

internal sealed class InferenceUsageConfiguration : IEntityTypeConfiguration<InferenceUsageRow>
{
    public void Configure(EntityTypeBuilder<InferenceUsageRow> builder)
    {
        builder.ToTable("usage", "inference");
        builder.HasKey(x => new { x.Scope, x.Month });
        builder.Property(x => x.Scope).HasMaxLength(50);
        builder.Property(x => x.Month).HasMaxLength(7);
    }
}

public sealed class InferenceUsageDesignTimeFactory
    : IDesignTimeDbContextFactory<InferenceUsageDbContext>
{
    public InferenceUsageDbContext CreateDbContext(string[] args) =>
        Create(
            Environment.GetEnvironmentVariable("UMBRINE_MIGRATION_CONNECTION")
                ?? "Host=localhost;Database=umbrine;Username=design-time"
        );

    internal static InferenceUsageDbContext Create(string connection) =>
        new(
            new DbContextOptionsBuilder<InferenceUsageDbContext>()
                .UseNpgsql(connection, pg => pg.MigrationsHistoryTable("__migrations", "inference"))
                .Options
        );
}

public static class InferenceDatabaseSetup
{
    public static async Task ApplyAsync(
        string setupConnectionString,
        bool provisionRuntime,
        CancellationToken token
    )
    {
        await using var db = InferenceUsageDesignTimeFactory.Create(setupConnectionString);
        await db.Database.MigrateAsync(token);
        await using var policies = AllowancePolicyDbContext.Create(setupConnectionString);
        await policies.Database.MigrateAsync(token);

        if (!provisionRuntime)
            return;

        // Customer preference audit is append-only and separate from the staff funding history,
        // which this login is never granted.
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(token);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA inference TO umbrine_customer;
            GRANT SELECT, INSERT, UPDATE ON inference.usage TO umbrine_customer;
            GRANT SELECT ON inference.limits TO umbrine_customer;
            GRANT SELECT, INSERT ON inference.runs, inference.organization_settings TO umbrine_customer;
            GRANT INSERT ON inference.organization_setting_history TO umbrine_customer;
            GRANT UPDATE ("IsEnabled", "Version") ON inference.organization_settings TO umbrine_customer;
            GRANT UPDATE ("FinishedAt", "Status", "ReportedTokens") ON inference.runs TO umbrine_customer;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(token);
    }

    public static async Task ProvisionOperatorAsync(
        string setupConnectionString,
        CancellationToken token
    )
    {
        await using var connection = new NpgsqlConnection(setupConnectionString);
        await connection.OpenAsync(token);
        await using var grants = new NpgsqlCommand(
            """
            GRANT USAGE ON SCHEMA inference TO umbrine_operator;
            GRANT SELECT, INSERT, UPDATE ON inference.limits TO umbrine_operator;
            GRANT SELECT ON inference.usage, inference.runs TO umbrine_operator;
            GRANT SELECT, INSERT ON inference.allowance_history TO umbrine_operator;
            """,
            connection
        );
        await grants.ExecuteNonQueryAsync(token);
    }
}
