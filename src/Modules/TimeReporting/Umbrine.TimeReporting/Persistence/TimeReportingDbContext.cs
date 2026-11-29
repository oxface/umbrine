using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.TimeReporting.Drafting;

namespace Umbrine.TimeReporting.Persistence;

public sealed class TimeReportingDbContext(
    DbContextOptions<TimeReportingDbContext> options,
    ITenantContextAccessor tenants
) : DbContext(options)
{
    internal const string Schema = "time_reporting";
    private string OrganizationKey => tenants.Current.RequireTenant().Value;
    internal Guid OrganizationId => Guid.Parse(OrganizationKey);

    internal DbSet<TimeEntryDraftThread> DraftAssistants => Set<TimeEntryDraftThread>();
    internal DbSet<TimeEntryRecord> Entries => Set<TimeEntryRecord>();
    internal DbSet<LeaveReportingEntry> LeaveEntries => Set<LeaveReportingEntry>();
    internal DbSet<OrganizationReportingSettings> Settings => Set<OrganizationReportingSettings>();
    internal DbSet<OvertimeRequest> OvertimeRequests => Set<OvertimeRequest>();
    internal DbSet<AbsenceReconciliation> AbsenceReconciliations => Set<AbsenceReconciliation>();
    internal DbSet<ReportingMonthClosure> MonthClosures => Set<ReportingMonthClosure>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new TimeEntryDraftThreadConfiguration());
        modelBuilder
            .Entity<TimeEntryDraftThread>()
            .HasTenantOwnership(
                row => row.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new TimeEntryConfiguration());
        modelBuilder.ApplyConfiguration(new LeaveReportingEntryConfiguration());
        modelBuilder.ApplyConfiguration(new TimeEntryHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new OrganizationReportingSettingsConfiguration());
        modelBuilder.ApplyConfiguration(new OvertimeRequestConfiguration());
        modelBuilder.ApplyConfiguration(new ReportingMonthClosureConfiguration());

        modelBuilder.ApplyConfiguration(new AbsenceReconciliationConfiguration());
        modelBuilder
            .Entity<AbsenceReconciliation>()
            .HasTenantOwnership(
                proposal => proposal.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            );

        modelBuilder
            .Entity<ReportingMonthClosure>()
            .HasTenantOwnership(
                closure => closure.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            );

        modelBuilder
            .Entity<OvertimeRequest>()
            .HasTenantOwnership(
                request => request.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            );

        modelBuilder
            .Entity<OrganizationReportingSettings>()
            .HasTenantOwnership(
                settings => settings.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            );

        modelBuilder
            .Entity<LeaveReportingEntry>()
            .HasTenantOwnership(
                entry => entry.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            );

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

        var history = modelBuilder.ConfigureAudit(Schema, "history");
        history.Property(row => row.Details).HasColumnType("jsonb");
        history.HasQueryFilter(row => row.TenantKey == OrganizationKey);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        this.ValidateTenantChanges(() => OrganizationId);
        this.ValidateAuditChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        this.ValidateTenantChanges(() => OrganizationId);
        this.ValidateAuditChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
