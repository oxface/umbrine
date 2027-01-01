using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Umbrine.Growth.AssessmentHistory;
using Umbrine.Growth.AssessorCapabilities;
using Umbrine.Growth.Experience;
using Umbrine.Growth.Framework;
using Umbrine.Growth.Mentoring;
using Umbrine.Growth.ObjectiveAssistance;
using Umbrine.Growth.ObjectiveReviews;
using Umbrine.Growth.PerformanceReviews;
using Umbrine.Growth.PerformanceReviews.Assistance;
using Umbrine.Growth.PlanningAssistance;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.Persistence;

public sealed partial class GrowthDbContext(
    DbContextOptions<GrowthDbContext> options,
    ITenantContextAccessor tenants
) : DbContext(options)
{
    internal Guid RequiredOrganization => Guid.Parse(RequiredOrganizationKey);
    internal string RequiredOrganizationKey => tenants.Current.RequireTenant().Value;
    internal DbSet<PlanningDraftConversationRow> PlanningDraftConversations =>
        Set<PlanningDraftConversationRow>();
    internal DbSet<AssessorCapabilityProfile> AssessorCapabilityProfiles =>
        Set<AssessorCapabilityProfile>();
    internal DbSet<Skill> Skills => Set<Skill>();
    internal DbSet<SkillRevisionRow> SkillRevisions => Set<SkillRevisionRow>();
    internal DbSet<SkillLevel> SkillLevels => Set<SkillLevel>();
    internal DbSet<SkillTagRow> Tags => Set<SkillTagRow>();
    internal DbSet<SkillTagAssignment> SkillTags => Set<SkillTagAssignment>();
    internal DbSet<TargetProfile> Profiles => Set<TargetProfile>();
    internal DbSet<TargetProfileRevisionRow> ProfileRevisions => Set<TargetProfileRevisionRow>();

    internal DbSet<HistoricalAssessment> HistoricalAssessments => Set<HistoricalAssessment>();
    internal DbSet<HistoricalBaseline> HistoricalBaselines => Set<HistoricalBaseline>();

    internal DbSet<Roadmap> Roadmaps => Set<Roadmap>();
    internal DbSet<RoadmapObjective> RoadmapObjectives => Set<RoadmapObjective>();
    internal DbSet<RoadmapParticipants> RoadmapParticipantSets => Set<RoadmapParticipants>();
    internal DbSet<RoadmapParticipantRow> RoadmapParticipants => Set<RoadmapParticipantRow>();
    internal DbSet<RoadmapAssessorSetRow> RoadmapAssessorSets => Set<RoadmapAssessorSetRow>();
    internal DbSet<RoadmapAssessorRow> RoadmapAssessors => Set<RoadmapAssessorRow>();
    internal DbSet<ObjectiveReview> ObjectiveReviews => Set<ObjectiveReview>();
    internal DbSet<ObjectiveClaimDraftRow> ObjectiveClaimDrafts => Set<ObjectiveClaimDraftRow>();
    internal DbSet<ObjectiveReviewRecord> ObjectiveReviewRecords => Set<ObjectiveReviewRecord>();

    internal DbSet<ObjectiveAssistanceConversationRow> ObjectiveAssistanceConversations =>
        Set<ObjectiveAssistanceConversationRow>();
    internal DbSet<ObjectiveAssistanceResultRow> ObjectiveAssistanceResults =>
        Set<ObjectiveAssistanceResultRow>();

    internal DbSet<PerformanceReview> PerformanceReviews => Set<PerformanceReview>();
    internal DbSet<ReviewRecurrenceSettings> ReviewRecurrenceSettings =>
        Set<ReviewRecurrenceSettings>();
    internal DbSet<FirstReviewTarget> FirstReviewTargets => Set<FirstReviewTarget>();
    internal DbSet<ReviewNotificationReceipt> ReviewNotificationReceipts =>
        Set<ReviewNotificationReceipt>();
    internal DbSet<ReviewCadenceChoice> ReviewCadenceChoices => Set<ReviewCadenceChoice>();
    internal DbSet<ReviewMeetingPlan> ReviewMeetingPlans => Set<ReviewMeetingPlan>();
    internal DbSet<PerformanceReviewRequest> PerformanceReviewRequests =>
        Set<PerformanceReviewRequest>();
    internal DbSet<ReviewParticipantRow> ReviewParticipants => Set<ReviewParticipantRow>();
    internal DbSet<ReviewDraftConversationRow> ReviewDraftConversations =>
        Set<ReviewDraftConversationRow>();
    internal DbSet<ReviewCoverageReportRow> ReviewCoverageReports => Set<ReviewCoverageReportRow>();
    internal DbSet<ReviewSourceRow> ReviewSources => Set<ReviewSourceRow>();
    internal DbSet<ReviewSubmissionRow> ReviewSubmissions => Set<ReviewSubmissionRow>();
    internal DbSet<ReviewEventRow> ReviewEvents => Set<ReviewEventRow>();
    internal DbSet<ReviewLevelOutcomeRow> ReviewLevelOutcomes => Set<ReviewLevelOutcomeRow>();

    internal DbSet<ExperienceRow> ExperienceEntries => Set<ExperienceRow>();
    internal DbSet<ExperiencePolicyRow> ExperiencePolicies => Set<ExperiencePolicyRow>();
    internal DbSet<ConfirmedExperienceRow> ConfirmedExperience => Set<ConfirmedExperienceRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("growth");
        modelBuilder
            .Entity<AssessorCapabilityProfile>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<AssessorCapabilitySkill>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<AssessorCapabilityTag>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<AssessorCapabilityEvidence>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ExperienceRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ExperienceSkillRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ExperienceEvidenceRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ExperiencePolicyRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ConfirmedExperienceRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewCoverageReportRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GrowthDbContext).Assembly);
        modelBuilder
            .Entity<ReviewNotificationReceipt>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<RoadmapAssessorSetRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<RoadmapAssessorRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ObjectiveReview>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ObjectiveClaimDraftRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ObjectiveReviewRecord>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<RoadmapParticipants>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<RoadmapParticipantRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<Skill>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SkillRevisionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SkillLevel>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SkillPoint>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SkillTagRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<SkillTagAssignment>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<TargetProfile>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<TargetProfileRevisionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<TargetProfileRequirement>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<Roadmap>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<RoadmapObjective>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HistoricalBaseline>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HistoricalAssessment>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HistoricalParticipantRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HistoricalSkillRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HistoricalSkillContributionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HistoricalExperienceRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HistoricalConclusionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<HistoricalReportedSummaryRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ObjectiveAssistanceConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ObjectiveAssistanceResultRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewRecurrenceSettings>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewCadenceChoice>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewMeetingPlan>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<FirstReviewTarget>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PerformanceReviewRequest>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PerformanceReview>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewStageRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewScopeRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewParticipantRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewDraftFindingRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewConsolidatedFindingRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewSubmissionRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewEventRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewLevelOutcomeRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewSourceRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<ReviewDraftConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder
            .Entity<PlanningDraftConversationRow>()
            .HasTenantOwnership(
                x => x.OrganizationId,
                () => RequiredOrganization,
                "OrganizationScope"
            );
        modelBuilder.ConfigureAgentCheckpoints("growth");
        modelBuilder.ConfigureAgentHistory("growth");
        modelBuilder.ConfigureConversationTranscript("growth");
        modelBuilder
            .Entity<AgentCheckpoint>()
            .HasQueryFilter(x => x.PartitionKey == RequiredOrganizationKey);
        modelBuilder
            .Entity<AgentHistorySnapshot>()
            .HasQueryFilter(x => x.PartitionKey == RequiredOrganizationKey);
        modelBuilder
            .Entity<ConversationEntry>()
            .HasQueryFilter(x => x.PartitionKey == RequiredOrganizationKey);
        var history = modelBuilder.ConfigureAudit("growth", "history");
        history.Property(x => x.Details).HasColumnType("jsonb");
        history.HasQueryFilter(x => x.TenantKey == RequiredOrganizationKey);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidateChanges();
        RejectFinishedReviewChanges(
            FinishedPerformanceReviews(ChangedPerformanceReviewIds()).Any()
        );
        var skills = ChangedSkillRevisions();
        if (skills.Length > 0)
            RejectPublishedSkillChanges(skills, PublishedSkillOwners(skills).ToArray());
        var profiles = ChangedProfileRevisions();
        if (profiles.Length > 0)
            RejectPublishedProfileChanges(profiles, PublishedProfileOwners(profiles).ToArray());
        var assessments = ChangedHistoricalAssessmentIds();
        if (assessments.Length > 0)
            RejectRecordedAssessmentChanges(RecordedAssessments(assessments).ToArray());
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default
    )
    {
        ValidateChanges();
        RejectFinishedReviewChanges(
            await FinishedPerformanceReviews(ChangedPerformanceReviewIds())
                .AnyAsync(cancellationToken)
        );
        var skills = ChangedSkillRevisions();
        if (skills.Length > 0)
            RejectPublishedSkillChanges(
                skills,
                await PublishedSkillOwners(skills).ToArrayAsync(cancellationToken)
            );
        var profiles = ChangedProfileRevisions();
        if (profiles.Length > 0)
            RejectPublishedProfileChanges(
                profiles,
                await PublishedProfileOwners(profiles).ToArrayAsync(cancellationToken)
            );
        var assessments = ChangedHistoricalAssessmentIds();
        if (assessments.Length > 0)
            RejectRecordedAssessmentChanges(
                await RecordedAssessments(assessments).ToArrayAsync(cancellationToken)
            );
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Abandons the current assistant-turn transaction and begins the one that records its failure.</summary>
    /// <remarks>
    /// Requires a current transaction and detaches every tracked entity. The caller commits and disposes
    /// the returned transaction, and must lock the conversation and then recheck live source access
    /// before writing any failure state.
    /// </remarks>
    internal async Task<IDbContextTransaction> BeginFailureRecordAsync(
        CancellationToken cancellationToken
    )
    {
        var turn = Database.CurrentTransaction!;
        await turn.RollbackAsync(cancellationToken);
        await turn.DisposeAsync();
        ChangeTracker.Clear();

        return await Database.BeginTransactionAsync(cancellationToken);
    }
}
