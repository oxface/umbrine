using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.Interviewers;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Preparation;
using Umbrine.Hiring.OpeningTypes;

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
    internal DbSet<Opening> Openings => Set<Opening>();
    internal DbSet<OpeningPreparation> OpeningPreparations => Set<OpeningPreparation>();
    internal DbSet<InterviewerExpertise> InterviewerExpertise => Set<InterviewerExpertise>();
    internal DbSet<OpeningInterviewerPool> OpeningInterviewerPools => Set<OpeningInterviewerPool>();
    internal DbSet<OpeningConversationRow> OpeningConversations => Set<OpeningConversationRow>();
    internal DbSet<OpeningType> OpeningTypes => Set<OpeningType>();
    internal DbSet<OpeningTypeRevisionRow> OpeningTypeRevisions => Set<OpeningTypeRevisionRow>();
    internal DbSet<OpeningTypeCriterionRow> OpeningTypeCriteria => Set<OpeningTypeCriterionRow>();

    internal DbSet<OpeningTypeConversationRow> OpeningTypeConversations =>
        Set<OpeningTypeConversationRow>();

    internal DbSet<InterviewContentItem> InterviewContent => Set<InterviewContentItem>();
    internal DbSet<InterviewContentRevisionRow> InterviewContentRevisions =>
        Set<InterviewContentRevisionRow>();
    internal DbSet<InterviewContentConversationRow> InterviewContentConversations =>
        Set<InterviewContentConversationRow>();

    internal DbSet<InterviewContentExclusionRow> InterviewContentExclusions =>
        Set<InterviewContentExclusionRow>();

    internal DbSet<InterviewContentBatchRow> InterviewContentBatches =>
        Set<InterviewContentBatchRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("hiring");
        modelBuilder
            .Entity<Opening>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningType>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningTypeRevisionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningTypeCriterionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningTypeConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewerExpertise>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningInterviewerPool>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningPreparation>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewContentItem>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewContentRevisionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewContentConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewContentExclusionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewContentBatchRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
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
        if (ChangedAssociations().Length > 0)
            GuardAssociations(PublishedAssociationOwners().ToArray());
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        Guard();
        if (ChangedAssociations().Length > 0)
            GuardAssociations(await PublishedAssociationOwners().ToArrayAsync(cancellationToken));
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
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
                .Entries<OpeningTypeRevisionRow>()
                .Where(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            if (
                entry.OriginalValues.GetValue<DateTimeOffset?>(
                    nameof(OpeningTypeRevisionRow.PublishedAt)
                )
                is not null
            )
                throw new InvalidOperationException(
                    "Published opening type revisions are immutable."
                );

        foreach (
            var entry in ChangeTracker
                .Entries<InterviewContentRevisionRow>()
                .Where(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            if (
                entry.OriginalValues.GetValue<bool>(nameof(InterviewContentRevisionRow.IsPublished))
            )
                throw new InvalidOperationException(
                    "Published interview-content revisions are immutable."
                );

        foreach (
            var entry in ChangeTracker
                .Entries<CriterionRevisionRow>()
                .Where(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            if (entry.OriginalValues.GetValue<bool>(nameof(CriterionRevisionRow.IsPublished)))
                throw new InvalidOperationException("Published criterion revisions are immutable.");
    }

    private OpeningTypeCriterionRow[] ChangedAssociations() =>
        ChangeTracker
            .Entries<OpeningTypeCriterionRow>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(x => x.Entity)
            .ToArray();

    private IQueryable<OpeningTypeRevisionRow> PublishedAssociationOwners()
    {
        var ids = ChangedAssociations().Select(x => x.OpeningTypeId).Distinct().ToArray();
        return OpeningTypeRevisions
            .AsNoTracking()
            .Where(x => ids.Contains(x.OpeningTypeId) && x.PublishedAt != null);
    }

    private void GuardAssociations(IReadOnlyList<OpeningTypeRevisionRow> published)
    {
        var keys = published.Select(x => (x.OpeningTypeId, x.Number)).ToHashSet();
        if (ChangedAssociations().Any(x => keys.Contains((x.OpeningTypeId, x.OpeningTypeRevision))))
            throw new InvalidOperationException(
                "Published opening type associations are immutable."
            );
    }
}
