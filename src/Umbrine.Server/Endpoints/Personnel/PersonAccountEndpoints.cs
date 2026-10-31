using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonAccountEndpoints
{
    internal static void Map(RouteGroupBuilder people, RouteGroupBuilder writes)
    {
        people
            .MapGet(
                "/account-link-candidates",
                (string organizationSlug, IPeople service, CancellationToken cancellationToken) =>
                    service.AccountCandidatesAsync(cancellationToken)
            )
            .WithName("ListPersonAccountCandidates")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        writes
            .MapPut(
                "/{personSlug}/account",
                (
                    string organizationSlug,
                    string personSlug,
                    LinkPersonAccount request,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.LinkAccountAsync(personSlug, request, cancellationToken)
            )
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("LinkPersonAccount")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        writes
            .MapPost(
                "/{personSlug}/account/unlink",
                (
                    string organizationSlug,
                    string personSlug,
                    UnlinkPersonAccount request,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.UnlinkAccountAsync(personSlug, request, cancellationToken)
            )
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("UnlinkPersonAccount")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
