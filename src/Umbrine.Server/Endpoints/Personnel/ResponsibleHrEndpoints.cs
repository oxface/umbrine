using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class ResponsibleHrEndpoints
{
    internal static void Map(RouteGroupBuilder people, RouteGroupBuilder writes)
    {
        people
            .MapGet(
                "/responsible-hr-candidates",
                (string organizationSlug, IPeople service, CancellationToken cancellationToken) =>
                    service.ResponsibleHrCandidatesAsync(cancellationToken)
            )
            .WithName("ListResponsibleHrCandidates")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{personSlug}/responsible-hr",
                (
                    string organizationSlug,
                    string personSlug,
                    ChangeResponsibleHr request,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.ChangeResponsibleHrAsync(personSlug, request, cancellationToken)
            )
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ChangeResponsibleHr")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
