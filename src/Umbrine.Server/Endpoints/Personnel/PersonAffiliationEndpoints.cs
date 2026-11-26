using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonAffiliationEndpoints
{
    internal static void Map(RouteGroupBuilder people, RouteGroupBuilder writes)
    {
        const string path = "/{personSlug}/affiliations";
        people
            .MapGet(
                path,
                (
                    string organizationSlug,
                    string personSlug,
                    IPersonAffiliations service,
                    CancellationToken token
                ) => service.GetAsync(personSlug, token)
            )
            .WithName("GetPersonAffiliations")
            .ProducesProblem(403);

        var changes = writes
            .MapGroup(path)
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422);
        changes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    RecordPersonAffiliation request,
                    IPersonAffiliations service,
                    CancellationToken token
                ) => service.RecordAsync(personSlug, request, token)
            )
            .WithName("RecordPersonAffiliation");
        changes
            .MapPost(
                "/{periodId:guid}/end",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    EndPersonAffiliation request,
                    IPersonAffiliations service,
                    CancellationToken token
                ) => service.EndAsync(personSlug, periodId, request, token)
            )
            .WithName("EndPersonAffiliation");
        changes
            .MapPost(
                "/{periodId:guid}/cancel",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    CancelPersonAffiliation request,
                    IPersonAffiliations service,
                    CancellationToken token
                ) => service.CancelAsync(personSlug, periodId, request, token)
            )
            .WithName("CancelPersonAffiliation");
    }
}
