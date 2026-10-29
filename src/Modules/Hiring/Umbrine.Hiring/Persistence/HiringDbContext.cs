using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Criteria;

namespace Umbrine.Hiring.Persistence;

public sealed class HiringDbContext(
    DbContextOptions<HiringDbContext> options,
    ITenantContextAccessor tenants
) : DbContext(options)
{
    internal Guid RequiredOrganization => Guid.Parse(RequiredOrganizationKey);
    internal string RequiredOrganizationKey => tenants.Current.RequireTenant().Value;
    internal DbSet<CriterionDefaultsRow> CriterionDefaults => Set<CriterionDefaultsRow>();
    internal DbSet<AssessmentCriterion> Criteria => Set<AssessmentCriterion>();
    internal DbSet<CriterionRevisionRow> Revisions => Set<CriterionRevisionRow>();
    internal DbSet<CriterionConversationRow> Conversations => Set<CriterionConversationRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("hiring");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HiringDbContext).Assembly);
        modelBuilder.ConfigureAgentCheckpoints("hiring");
        modelBuilder.ConfigureAgentHistory("hiring");
        modelBuilder.ConfigureConversationTranscript("hiring");
        modelBuilder
            .Entity<AgentCheckpoint>()
            .HasQueryFilter(x => x.PartitionKey == RequiredOrganizationKey);
        modelBuilder
            .Entity<AgentHistorySnapshot>()
            .HasQueryFilter(x => x.PartitionKey == RequiredOrganizationKey);
        modelBuilder
            .Entity<ConversationEntry>()
            .HasQueryFilter(x => x.PartitionKey == RequiredOrganizationKey);
        modelBuilder
            .Entity<AssessmentCriterion>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CriterionRevisionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CriterionConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CriterionDefaultsRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        var history = modelBuilder.ConfigureAudit("hiring", "history");
        history.Property(x => x.Details).HasColumnType("jsonb");
        history.HasQueryFilter(x => x.TenantKey == RequiredOrganizationKey);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Guard();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        Guard();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void Guard()
    {
        this.ValidateTenantChanges(() => RequiredOrganization);
        this.ValidateAuditChanges();
        this.ValidateAgentCheckpointsChanges(RequiredOrganizationKey);
        this.ValidateAgentHistoryChanges(RequiredOrganizationKey);
        this.ValidateConversationTranscriptChanges(RequiredOrganizationKey);
        foreach (
            var entry in ChangeTracker
                .Entries<CriterionRevisionRow>()
                .Where(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            if (entry.OriginalValues.GetValue<bool>(nameof(CriterionRevisionRow.IsPublished)))
                throw new InvalidOperationException("Published criterion revisions are immutable.");
    }
}
