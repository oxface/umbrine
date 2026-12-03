using Umbrine.Hiring;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class HiringEndpoints
{
    internal static IServiceCollection AddHiringHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<HiringExceptionHandler>();
        return services.AddHiringModule(connectionString);
    }

    internal static void Map(RouteGroupBuilder organization)
    {
        CriterionDefaultsEndpoints.Map(organization);
        InterviewMethodEndpoints.Map(organization);
        InterviewReportFormatDefaultsEndpoints.Map(organization);
        OpeningTypeEndpoints.Map(organization);
        OpeningEndpoints.Map(organization);
        HiringWorkflowEndpoints.Map(organization);
        InterviewSessionEndpoints.Map(organization);
        CandidateEndpoints.Map(organization);
        ConsiderationEndpoints.Map(organization);
        InterviewerEndpoints.Map(organization);
        CriterionEndpoints.Map(organization);
        InterviewContentEndpoints.Map(organization);
    }
}
