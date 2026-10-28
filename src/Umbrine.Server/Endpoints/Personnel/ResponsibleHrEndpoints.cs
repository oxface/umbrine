using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class ResponsibleHrEndpoints
{
    internal static void Map(RouteGroupBuilder people)
    {
        people
            .MapGet(
                "/responsible-hr-candidates",
                (string organizationSlug, IPeople service, CancellationToken token) =>
                    service.ResponsibleHrCandidatesAsync(token)
            )
            .WithName("ListResponsibleHrCandidates")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        people
            .MapPut(
                "/{personSlug}/responsible-hr",
                (
                    string organizationSlug,
                    string personSlug,
                    ChangeResponsibleHr request,
                    IPeople service,
                    CancellationToken token
                ) => service.ChangeResponsibleHrAsync(personSlug, request, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ChangeResponsibleHr")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
