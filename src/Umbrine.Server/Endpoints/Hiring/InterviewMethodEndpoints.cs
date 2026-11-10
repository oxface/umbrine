using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewMethodEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var methods = organization.MapGroup("/hiring/interview-methods").WithTags("Hiring");
        methods
            .MapGet(
                "/organization",
                (
                    string organizationSlug,
                    IInterviewMethods service,
                    CancellationToken cancellationToken
                ) => service.GetOrganizationAsync(cancellationToken)
            )
            .WithName("GetOrganizationInterviewMethod");
        methods
            .MapGet(
                "/personal",
                (
                    string organizationSlug,
                    IInterviewMethods service,
                    CancellationToken cancellationToken
                ) => service.GetPersonalAsync(cancellationToken)
            )
            .WithName("GetPersonalInterviewMethod");
        methods
            .MapPut(
                "/organization",
                (
                    string organizationSlug,
                    SaveInterviewMethod request,
                    IInterviewMethods service,
                    CancellationToken cancellationToken
                ) => service.SaveOrganizationAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("SaveOrganizationInterviewMethod");
        methods
            .MapPut(
                "/personal",
                (
                    string organizationSlug,
                    SaveInterviewMethod request,
                    IInterviewMethods service,
                    CancellationToken cancellationToken
                ) => service.SavePersonalAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("SavePersonalInterviewMethod");
    }
}
