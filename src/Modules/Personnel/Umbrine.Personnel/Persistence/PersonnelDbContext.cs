using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.Personnel.Absence;
using Umbrine.Personnel.Affiliations;
using Umbrine.Personnel.Checklists;
using Umbrine.Personnel.Checklists.Drafting;
using Umbrine.Personnel.Notifications;
using Umbrine.Personnel.ReportingLines;
using Umbrine.Personnel.Technology;

namespace Umbrine.Personnel.Persistence;

public sealed class PersonnelDbContext(
    DbContextOptions<PersonnelDbContext> options,
    ITenantContextAccessor tenants
) : DbContext(options)
{
    internal Guid RequiredOrganization => Guid.Parse(RequiredOrganizationKey);
    private string RequiredOrganizationKey => tenants.Current.RequireTenant().Value;
    internal DbSet<TechnologyExperienceEntry> TechnologyExperience =>
        Set<TechnologyExperienceEntry>();
    internal DbSet<PersonRow> People => Set<PersonRow>();
    internal DbSet<EmploymentCorrectionRow> EmploymentCorrections => Set<EmploymentCorrectionRow>();
    internal DbSet<AbsenceRecord> Absences => Set<AbsenceRecord>();
    internal DbSet<WorkflowNotificationReceipt> WorkflowNotificationReceipts =>
        Set<WorkflowNotificationReceipt>();
    internal DbSet<PersonRoleAssignmentRow> RoleAssignments => Set<PersonRoleAssignmentRow>();
    internal DbSet<PersonAffiliationTimeline> AffiliationTimelines =>
        Set<PersonAffiliationTimeline>();
    internal DbSet<PersonAffiliation> Affiliations => Set<PersonAffiliation>();
    internal DbSet<PersonReportingTimeline> ReportingTimelines => Set<PersonReportingTimeline>();
    internal DbSet<PersonReportingLine> ReportingLines => Set<PersonReportingLine>();

    internal DbSet<ChecklistCaseRecord> ChecklistCases => Set<ChecklistCaseRecord>();
    internal DbSet<ChecklistActivityRecord> ChecklistActivities => Set<ChecklistActivityRecord>();
    internal DbSet<ChecklistPresetRecord> ChecklistPresets => Set<ChecklistPresetRecord>();

    internal DbSet<ProbationCaseRow> ProbationCases => Set<ProbationCaseRow>();
    internal DbSet<ProbationPresetRow> ProbationPresets => Set<ProbationPresetRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("personnel");
        modelBuilder.ApplyConfiguration(new PersonConfiguration());
        modelBuilder.ApplyConfiguration(new PersonAffiliationTimelineConfiguration());
        modelBuilder.ApplyConfiguration(new PersonAffiliationConfiguration());
        modelBuilder
            .Entity<PersonAffiliationTimeline>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PersonAffiliation>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new PersonReportingTimelineConfiguration());
        modelBuilder.ApplyConfiguration(new PersonReportingLineConfiguration());
        modelBuilder
            .Entity<PersonReportingTimeline>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PersonReportingLine>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new ChecklistDraftConversationConfiguration());
        modelBuilder
            .Entity<ChecklistDraftConversationRow>()
            .HasTenantOwnership(
                row => row.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new ChecklistCaseConfiguration());
        modelBuilder
            .Entity<ChecklistCaseRecord>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new ChecklistActivityConfiguration());
        modelBuilder
            .Entity<ChecklistActivityRecord>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new ChecklistPresetActivityConfiguration());
        modelBuilder
            .Entity<ChecklistPresetActivityRecord>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new ChecklistPresetConfiguration());
        modelBuilder
            .Entity<ChecklistPresetRecord>()
            .HasTenantOwnership(
                item => item.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new TechnologyExperienceConfiguration());
        modelBuilder
            .Entity<TechnologyExperienceEntry>()
            .HasTenantOwnership(
                entry => entry.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new AbsenceConfiguration());
        modelBuilder
            .Entity<AbsenceRecord>()
            .HasTenantOwnership(
                row => row.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new WorkflowNotificationReceiptConfiguration());
        modelBuilder
            .Entity<WorkflowNotificationReceipt>()
            .HasTenantOwnership(
                row => row.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new EmploymentCorrectionConfiguration());
        modelBuilder
            .Entity<EmploymentCorrectionRow>()
            .HasTenantOwnership(
                row => row.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new EmploymentPeriodConfiguration());
        modelBuilder
            .Entity<EmploymentPeriodRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfiguration(new PersonRoleAssignmentConfiguration());
        modelBuilder
            .Entity<PersonRoleAssignmentRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PersonRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ConfigureProbation(() => RequiredOrganization);
        modelBuilder
            .Entity<ProbationCaseRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ProbationPresetRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        var history = modelBuilder.ConfigureAudit("personnel", "history");
        history.Property(x => x.Details).HasColumnType("jsonb");
        history.HasQueryFilter(x => x.TenantKey == RequiredOrganizationKey);
    }

    /// <summary>Serializes date-sensitive Personnel writes and authorization against the same person.</summary>
    internal Task<int> LockPersonAsync(Guid personId, CancellationToken cancellationToken) =>
        Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM personnel.people WHERE \"OrganizationId\" = {RequiredOrganization} AND \"Id\" = {personId} FOR UPDATE",
            cancellationToken
        );

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        this.ValidateTenantChanges(() => RequiredOrganization);
        this.ValidateAuditChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        this.ValidateTenantChanges(() => RequiredOrganization);
        this.ValidateAuditChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
