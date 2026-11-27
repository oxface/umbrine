using Umbrine.Growth;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class GrowthEndpoints
{
    internal static IServiceCollection AddGrowthHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<GrowthExceptionHandler>();
        return services.AddGrowthModule(connectionString);
    }

    internal static void Map(RouteGroupBuilder organization)
    {
        var framework = organization.MapGroup("/growth").WithTags("Growth").ProducesProblem(404);
        var skills = framework.MapGroup("/skills");
        SkillReadEndpoints.Map(skills);
        SkillWriteEndpoints.Map(skills.MapGroup("").AddEndpointFilter<ValidateAntiforgery>());
        var profiles = framework.MapGroup("/target-profiles");
        TargetProfileReadEndpoints.Map(profiles);
        TargetProfileWriteEndpoints.Map(
            profiles.MapGroup("").AddEndpointFilter<ValidateAntiforgery>()
        );
        SkillTagEndpoints.Map(framework.MapGroup("/tags"));
        AssessorCapabilityEndpoints.Map(framework.MapGroup("/me/assessor-capabilities"));
        MyAssessmentHistoryEndpoints.Map(framework.MapGroup("/me/assessment-history"));
        HistoricalBaselineEndpoints.Map(framework);
        MentoringEndpoints.Map(framework.MapGroup("/mentoring"));
        SharedRoadmapEndpoints.Map(framework.MapGroup("/shared-roadmaps"));
        ObjectiveReviewEndpoints.Map(framework);
        ExperienceEndpoints.Map(framework);
        PerformanceReviewEndpoints.Map(framework.MapGroup("/performance-reviews"));
        ObjectiveAssistanceEndpoints.Map(framework);
        PlanningAssistanceEndpoints.Map(framework.MapGroup("/assistance/planning"));
        MyRoadmapsEndpoints.Map(framework.MapGroup("/me/roadmaps"));
        var roadmap = framework.MapGroup("/me/roadmap");
        roadmap
            .MapGet(
                "/participants",
                (
                    string organizationSlug,
                    IMyRoadmapParticipants service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(cancellationToken)
            )
            .WithName("GetMyGrowthRoadmapParticipants");
        MyRoadmapReadEndpoints.Map(roadmap);
        MyRoadmapWriteEndpoints.Map(roadmap.MapGroup("").AddEndpointFilter<ValidateAntiforgery>());
        MyRoadmapFrameworkEndpoints.Map(roadmap.MapGroup("/framework"));
    }
}
