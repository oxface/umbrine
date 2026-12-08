using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Gloaming.Tenancy;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations;
using Umbrine.Hiring.Considerations.Preparation;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.Interviewers;
using Umbrine.Hiring.InterviewMethods;
using Umbrine.Hiring.Interviews;
using Umbrine.Hiring.Interviews.Reports;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Blueprints;
using Umbrine.Hiring.Openings.Preparation;
using Umbrine.Hiring.OpeningTypes;
using Umbrine.Hiring.Workflows;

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
    internal DbSet<OpeningAddress> OpeningAddresses => Set<OpeningAddress>();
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

    internal DbSet<OpeningBlueprint> OpeningBlueprints => Set<OpeningBlueprint>();
    internal DbSet<OpeningBlueprintConversationRow> OpeningBlueprintConversations =>
        Set<OpeningBlueprintConversationRow>();

    internal DbSet<Candidate> Candidates => Set<Candidate>();
    internal DbSet<Consideration> Considerations => Set<Consideration>();
    internal DbSet<InterviewPreparation> InterviewPreparations => Set<InterviewPreparation>();
    internal DbSet<InterviewPreparationConversationRow> InterviewPreparationConversations =>
        Set<InterviewPreparationConversationRow>();
    internal DbSet<CandidateBriefConversationRow> CandidateBriefConversations =>
        Set<CandidateBriefConversationRow>();

    internal DbSet<InterviewReportCompletion> InterviewReportCompletions =>
        Set<InterviewReportCompletion>();
    internal DbSet<InterviewReport> InterviewReports => Set<InterviewReport>();
    internal DbSet<InterviewReportFormatDefaultsRow> InterviewReportFormatDefaults =>
        Set<InterviewReportFormatDefaultsRow>();
    internal DbSet<InterviewReportConversationRow> InterviewReportConversations =>
        Set<InterviewReportConversationRow>();

    internal DbSet<InterviewSession> InterviewSessions => Set<InterviewSession>();
    internal DbSet<InterviewNotesRecord> InterviewNotes => Set<InterviewNotesRecord>();
    internal DbSet<OrganizationInterviewMethod> OrganizationInterviewMethods =>
        Set<OrganizationInterviewMethod>();
    internal DbSet<PersonalInterviewMethod> PersonalInterviewMethods =>
        Set<PersonalInterviewMethod>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("hiring");
        modelBuilder
            .Entity<HiringWorkflowStageRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HiringWorkflowInterviewRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HiringWorkflowQuestionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HiringWorkflowSectionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HiringPipelineAssessment>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HiringPipelineDecision>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HiringPipelineCase>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HiringWorkflowRevision>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningHiringWorkflowRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewReportCompletion>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CompletedReportFinding>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CompletedReportSource>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewReport>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReportFinding>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewReportConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewReportFormatDefaultsRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OrganizationInterviewMethod>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PersonalInterviewMethod>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewEvidenceRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewNotesRecord>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SessionRubricLevel>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SessionCriterion>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SessionMaterial>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SessionParticipant>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SessionSection>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SessionTimeSlice>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewSession>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningAddress>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewPreparationConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewPreparation>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PreparedSection>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PreparedMaterialRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<Candidate>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<Consideration>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CandidateBriefFindingRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CandidateBriefWarningRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CandidateBriefConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ExcludedContentCriterion>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ExcludedContentGuidance>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CriterionRubricLevel>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<CriterionDefaultLevel>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningAdditionalCriterion>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningRequirement>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ContentCriterion>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ContentLevelGuidance>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<InterviewerQualificationEntry>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<BlueprintSection>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<BlueprintSectionCriterion>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningBlueprint>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<OpeningBlueprintConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );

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
        GuardPublishedChildren();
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
        await GuardPublishedChildrenAsync(cancellationToken);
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

    private void GuardPublishedChildren()
    {
        var criteria = ChangedRubricRevisions();
        if (criteria.Length > 0)
            RejectPublishedRubricChanges(criteria, PublishedRubricOwners(criteria).ToArray());
        var content = ChangedContentRevisions();
        if (content.Length > 0)
            RejectPublishedContentChanges(content, PublishedContentOwners(content).ToArray());
    }

    private async Task GuardPublishedChildrenAsync(CancellationToken cancellationToken)
    {
        var criteria = ChangedRubricRevisions();
        if (criteria.Length > 0)
            RejectPublishedRubricChanges(
                criteria,
                await PublishedRubricOwners(criteria).ToArrayAsync(cancellationToken)
            );
        var content = ChangedContentRevisions();
        if (content.Length > 0)
            RejectPublishedContentChanges(
                content,
                await PublishedContentOwners(content).ToArrayAsync(cancellationToken)
            );
    }

    private (Guid Id, int Revision)[] ChangedRubricRevisions() =>
        ChangeTracker
            .Entries<CriterionRubricLevel>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(x => (x.Entity.CriterionId, x.Entity.Revision))
            .Distinct()
            .ToArray();

    private (Guid Id, int Revision)[] ChangedContentRevisions() =>
        ChangeTracker
            .Entries<ContentCriterion>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(x => (x.Entity.ItemId, x.Entity.ContentRevision))
            .Concat(
                ChangeTracker
                    .Entries<ContentLevelGuidance>()
                    .Where(x =>
                        x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                    )
                    .Select(x => (x.Entity.ItemId, x.Entity.ContentRevision))
            )
            .Distinct()
            .ToArray();

    private IQueryable<CriterionRevisionRow> PublishedRubricOwners(
        (Guid Id, int Revision)[] changed
    )
    {
        var ids = changed.Select(x => x.Id).Distinct().ToArray();
        return Revisions
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => ids.Contains(x.CriterionId) && x.IsPublished);
    }

    private IQueryable<InterviewContentRevisionRow> PublishedContentOwners(
        (Guid Id, int Revision)[] changed
    )
    {
        var ids = changed.Select(x => x.Id).Distinct().ToArray();
        return InterviewContentRevisions
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => ids.Contains(x.ItemId) && x.IsPublished);
    }

    private static void RejectPublishedRubricChanges(
        (Guid Id, int Revision)[] changed,
        CriterionRevisionRow[] published
    )
    {
        var keys = published.Select(x => (x.CriterionId, x.Number)).ToHashSet();
        if (changed.Any(keys.Contains))
            throw new InvalidOperationException("Published criterion revisions are immutable.");
    }

    private static void RejectPublishedContentChanges(
        (Guid Id, int Revision)[] changed,
        InterviewContentRevisionRow[] published
    )
    {
        var keys = published.Select(x => (x.ItemId, x.Number)).ToHashSet();
        if (changed.Any(keys.Contains))
            throw new InvalidOperationException(
                "Published interview-content revisions are immutable."
            );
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
