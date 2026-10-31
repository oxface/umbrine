using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonWriteEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    PersonProfile request,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(request, cancellationToken)
            )
            .ProducesProblem(400)
            .ProducesProblem(422)
            .WithName("CreatePersonDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{personSlug}/draft",
                (
                    string organizationSlug,
                    string personSlug,
                    SavePersonDraft request,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.SaveDraftAsync(personSlug, request, cancellationToken)
            )
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("SavePersonDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "/{personSlug}/apply",
                (
                    string organizationSlug,
                    string personSlug,
                    ApplyPersonProfile request,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(personSlug, request.ExpectedVersion, cancellationToken)
            )
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ApplyPersonProfile")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
