using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonAccountEndpoints
{
    internal static void Map(RouteGroupBuilder people)
    {
        people
            .MapGet(
                "/account-link-candidates",
                (string organizationSlug, IPeople service, CancellationToken token) =>
                    service.AccountCandidatesAsync(token)
            )
            .WithName("ListPersonAccountCandidates")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        people
            .MapPut(
                "/{personSlug}/account",
                (
                    string organizationSlug,
                    string personSlug,
                    LinkPersonAccount request,
                    IPeople service,
                    CancellationToken token
                ) => service.LinkAccountAsync(personSlug, request, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("LinkPersonAccount")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        people
            .MapPost(
                "/{personSlug}/account/unlink",
                (
                    string organizationSlug,
                    string personSlug,
                    UnlinkPersonAccount request,
                    IPeople service,
                    CancellationToken token
                ) => service.UnlinkAccountAsync(personSlug, request, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("UnlinkPersonAccount")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
