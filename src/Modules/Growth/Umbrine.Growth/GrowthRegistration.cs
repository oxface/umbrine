using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.AssessmentHistory;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Experience;
using Umbrine.Growth.Expertise;
using Umbrine.Growth.Framework;
using Umbrine.Growth.Mentoring;
using Umbrine.Growth.ObjectiveAssistance;
using Umbrine.Growth.ObjectiveReviews;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.PlanningAssistance;
using Umbrine.Growth.Roadmaps;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth;

public static class GrowthRegistration
{
    public static IServiceCollection AddGrowthModule(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddSingleton(new BusinessPermissionDefinition(GrowthPermissions.ViewFramework));
        services.AddSingleton(
            new BusinessPermissionDefinition(GrowthPermissions.MaintainFramework)
        );
        services.AddDbContextFactory<GrowthDbContext>(
            options =>
                options.UseNpgsql(connectionString, postgres =>
                    postgres
                        .MigrationsHistoryTable("__migrations", "growth")
                        .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
                ),
            ServiceLifetime.Scoped
        );
        services.AddTenantOwnershipSaveGuard<GrowthDbContext>();
        services.AddAuditSaveGuard<GrowthDbContext>();
        services.AddPartitionedRecordsSaveGuard<GrowthDbContext>(db => db.RequiredOrganizationKey);
        services.AddPostgresTenantRls<GrowthDbContext>(RlsScope.TransactionOrConnection);
        services.AddSingleton(new BusinessPermissionDefinition(GrowthPermissions.ManageOwnRoadmap));
        services.AddSingleton(
            new BusinessPermissionDefinition(HistoricalBaselinePermissions.Confirm)
        );
        services.AddScoped<HistoricalBaselines>();
        services.AddScoped<IMyHistoricalBaselines>(sp =>
            sp.GetRequiredService<HistoricalBaselines>()
        );
        services.AddScoped<IHistoricalBaselineReviews>(sp =>
            sp.GetRequiredService<HistoricalBaselines>()
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(GrowthPermissions.CoordinateMentoring)
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(GrowthPermissions.ViewAssignedRoadmaps)
        );
        foreach (
            var permission in new[]
            {
                PerformanceReviewPermissions.Prepare,
                PerformanceReviewPermissions.ConfigureRecurrence,
                PerformanceReviewPermissions.Contribute,
                PerformanceReviewPermissions.Consolidate,
                PerformanceReviewPermissions.Approve,
                PerformanceReviewPermissions.ReturnStage,
                PerformanceReviewPermissions.IncludeSources,
                PerformanceReviewPermissions.Cancel,
            }
        )
            services.AddSingleton(new BusinessPermissionDefinition(permission));
        services.AddScoped<AssessorCapabilities.AssessorEvidenceSources>();
        services.AddScoped<IMyAssessorCapabilities, AssessorCapabilities.AssessorCapabilities>();
        services.AddScoped<IJobProfileDirectory, JobProfileDirectory>();
        services.AddScoped<PracticalExperience>();
        services.AddScoped<IPracticalExperience>(p => p.GetRequiredService<PracticalExperience>());
        services.AddScoped<IExperiencePolicies, ExperiencePolicies>();
        services.AddScoped<PerformanceReviews.Assistance.ReviewDraftRunner>();
        services.AddScoped<PerformanceReviews.PerformanceReviews>();
        services.AddScoped<IPerformanceReviewAssistance>(provider =>
            provider.GetRequiredService<PerformanceReviews.PerformanceReviews>()
        );
        services.AddScoped<IPerformanceReviews>(provider =>
            provider.GetRequiredService<PerformanceReviews.PerformanceReviews>()
        );
        services.AddScoped<IPerformanceReviewRequests>(provider =>
            provider.GetRequiredService<PerformanceReviews.PerformanceReviews>()
        );
        services.AddScoped<IPerformanceReviewRecurrence>(provider =>
            provider.GetRequiredService<PerformanceReviews.PerformanceReviews>()
        );
        services.AddScoped<IPerformanceReviewMeetings>(provider =>
            provider.GetRequiredService<PerformanceReviews.PerformanceReviews>()
        );
        services.AddScoped<ISupportingPerformanceReviews>(provider =>
            provider.GetRequiredService<PerformanceReviews.PerformanceReviews>()
        );
        services.AddScoped<IProfessionalExpertiseDirectory, ProfessionalExpertiseDirectory>();
        services.AddScoped<IConfirmedSkillLevels>(provider =>
            provider.GetRequiredService<PerformanceReviews.PerformanceReviews>()
        );
        services.AddScoped<ObjectiveAssistanceSources>();
        services.AddScoped<ObjectiveAssistanceRunner>();
        services.AddScoped<ObjectiveAssistanceConversations>();
        services.AddScoped<IMyObjectiveAssistance>(provider =>
            provider.GetRequiredService<ObjectiveAssistanceConversations>()
        );
        services.AddScoped<IAssignedObjectiveAssistance>(provider =>
            provider.GetRequiredService<ObjectiveAssistanceConversations>()
        );
        services.AddScoped<ISharedObjectiveAssistance>(provider =>
            provider.GetRequiredService<ObjectiveAssistanceConversations>()
        );
        services.AddScoped<MentoringAccess>();
        services.AddSingleton(
            new BusinessPermissionDefinition(GrowthPermissions.ApproveAssignedObjectives)
        );
        services.AddScoped<ObjectiveReviews.ObjectiveReviews>();
        services.AddScoped<IMyObjectiveReviews>(provider =>
            provider.GetRequiredService<ObjectiveReviews.ObjectiveReviews>()
        );
        services.AddScoped<IAssignedObjectiveReviews>(provider =>
            provider.GetRequiredService<ObjectiveReviews.ObjectiveReviews>()
        );
        services.AddScoped<ISharedObjectiveReviews>(provider =>
            provider.GetRequiredService<ObjectiveReviews.ObjectiveReviews>()
        );
        services.AddScoped<RoadmapAssessorDirectory>();
        services.AddScoped<IRoadmapAssessorReadership, RoadmapAssessorReadership>();
        services.AddScoped<IRoadmapAssessors, RoadmapAssessorAssignments>();
        services.AddScoped<IMyObjectiveReviewWork>(provider =>
            provider.GetRequiredService<ObjectiveReviews.ObjectiveReviews>()
        );
        services.AddScoped<IMyGrowthInbox, GrowthInbox>();
        services.AddScoped<GrowthNotifications>();
        services.AddScoped<IMyGrowthNotifications>(sp =>
            sp.GetRequiredService<GrowthNotifications>()
        );
        services.AddScoped<IGrowthNotificationEmailDelivery>(sp =>
            sp.GetRequiredService<GrowthNotifications>()
        );
        services.AddScoped<ParticipantDirectory>();
        services.AddScoped<IMentoringAssignments, MentoringAssignments>();
        services.AddScoped<IOffboardingMentoringHandover, OffboardingMentoringHandover>();
        services.AddScoped<IMyRoadmapParticipants, MyRoadmapParticipants>();
        services.AddScoped<ISharedRoadmaps, SharedRoadmaps>();
        services.AddScoped<RoadmapAuthorization>();
        services.AddScoped<RoadmapFramework>();
        services.AddScoped<IMyRoadmapFramework>(provider =>
            provider.GetRequiredService<RoadmapFramework>()
        );
        services.AddScoped<RoadmapStartingLevels>();
        services.AddScoped<Assistance.GrowthDraftRuntime>();
        services.AddScoped<PlanningDraftSources>();
        services.AddScoped<PlanningDraftRunner>();
        services.AddScoped<IGrowthPlanningAssistance, PlanningAssistance.PlanningAssistance>();
        services.AddScoped<MyRoadmap>();
        services.AddScoped<IMyRoadmap>(provider => provider.GetRequiredService<MyRoadmap>());
        services.AddScoped<IMyAssessmentHistory, MyAssessmentHistory>();
        services.AddScoped<FrameworkAuthorization>();
        services.AddScoped<GrowthAudit>();
        services.AddScoped<Skills>();
        services.AddScoped<ISkills>(provider => provider.GetRequiredService<Skills>());
        services.AddScoped<ISkillTags, SkillTags>();
        services.AddScoped<TargetProfiles>();
        services.AddScoped<ITargetProfiles>(provider =>
            provider.GetRequiredService<TargetProfiles>()
        );
        return services;
    }
}
