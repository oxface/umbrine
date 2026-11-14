using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Umbrine.Access.Contracts;
using Umbrine.Growth.AssessmentHistory;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Framework;
using Umbrine.Growth.Mentoring;
using Umbrine.Growth.ObjectiveAssistance;
using Umbrine.Growth.ObjectiveReviews;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;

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
        services.AddDbContext<GrowthDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                postgres =>
                    postgres
                        .MigrationsHistoryTable("__migrations", "growth")
                        .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
            )
        );
        services.AddSingleton(new BusinessPermissionDefinition(GrowthPermissions.ManageOwnRoadmap));
        services.AddSingleton(
            new BusinessPermissionDefinition(GrowthPermissions.CoordinateMentoring)
        );
        services.AddSingleton(
            new BusinessPermissionDefinition(GrowthPermissions.ViewAssignedRoadmaps)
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
        services.AddScoped<ParticipantDirectory>();
        services.AddScoped<IMentoringAssignments, MentoringAssignments>();
        services.AddScoped<IMyRoadmapParticipants, MyRoadmapParticipants>();
        services.AddScoped<ISharedRoadmaps, SharedRoadmaps>();
        services.AddScoped<RoadmapAuthorization>();
        services.AddScoped<RoadmapFramework>();
        services.AddScoped<IMyRoadmapFramework>(provider =>
            provider.GetRequiredService<RoadmapFramework>()
        );
        services.AddScoped<IMyRoadmap, MyRoadmap>();
        services.AddScoped<IMyAssessmentHistory, MyAssessmentHistory>();
        services.AddScoped<FrameworkAuthorization>();
        services.AddScoped<GrowthAudit>();
        services.AddScoped<ISkills, Skills>();
        services.AddScoped<ISkillTags, SkillTags>();
        services.AddScoped<ITargetProfiles, TargetProfiles>();
        return services;
    }
}
