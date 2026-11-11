using Umbrine.Growth;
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
    }
}
