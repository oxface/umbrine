using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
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
        modelBuilder.HasRlsSetting("umbrine.organization_id");
        modelBuilder.ApplyConfiguration(new TimeEntryDraftThreadConfiguration());
        modelBuilder
            .Entity<TimeEntryDraftThread>()
            .HasTenantOwnership(
                row => row.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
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
            )
            .HasRls();

        modelBuilder
            .Entity<ReportingMonthClosure>()
            .HasTenantOwnership(
                closure => closure.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();

        modelBuilder
            .Entity<OvertimeRequest>()
            .HasTenantOwnership(
                request => request.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();

        modelBuilder
            .Entity<OrganizationReportingSettings>()
            .HasTenantOwnership(
                settings => settings.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();

        modelBuilder
            .Entity<LeaveReportingEntry>()
            .HasTenantOwnership(
                entry => entry.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();

        modelBuilder
            .Entity<TimeEntryRecord>()
            .HasTenantOwnership(
                entry => entry.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();
        modelBuilder
            .Entity<TimeEntryHistoryRecord>()
            .HasTenantOwnership(
                entry => entry.OrganizationId,
                () => OrganizationId,
                "OrganizationScope"
            )
            .HasRls();

        var history = modelBuilder.ConfigureAudit(Schema, "history");
        history.Property(row => row.Details).HasColumnType("jsonb");
        history.HasQueryFilter(row => row.TenantKey == OrganizationKey);
        history.HasRlsPolicy(nameof(AuditRecord.TenantKey));
    }
}
