using Umbrine.Personnel;
using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonnelEndpoints
{
    internal static IServiceCollection AddPersonnelHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<PersonnelExceptionHandler>();
        return services.AddPersonnelModule(connectionString);
    }

    internal static void Map(RouteGroupBuilder organization)
    {
        var people = organization
            .MapGroup("/personnel/people")
            .WithTags("Personnel")
            .ProducesProblem(404);
        PersonAccountEndpoints.Map(people);
        ResponsibleHrEndpoints.Map(people);
        people
            .MapGet(
                "",
                (string organizationSlug, IPeople service, CancellationToken token) =>
                    service.ListAsync(token)
            )
            .WithName("ListPeople")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        people
            .MapPost(
                "",
                (
                    string organizationSlug,
                    PersonProfile request,
                    IPeople service,
                    CancellationToken token
                ) => service.CreateAsync(request, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(422)
            .WithName("CreatePersonDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        people
            .MapGet(
                "/{personSlug}",
                (
                    string organizationSlug,
                    string personSlug,
                    IPeople service,
                    CancellationToken token
                ) => service.GetAsync(personSlug, token)
            )
            .WithName("GetPerson")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        people
            .MapPut(
                "/{personSlug}/draft",
                (
                    string organizationSlug,
                    string personSlug,
                    SavePersonDraft request,
                    IPeople service,
                    CancellationToken token
                ) => service.SaveDraftAsync(personSlug, request, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("SavePersonDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        people
            .MapPost(
                "/{personSlug}/apply",
                (
                    string organizationSlug,
                    string personSlug,
                    ApplyPersonProfile request,
                    IPeople service,
                    CancellationToken token
                ) => service.ApplyAsync(personSlug, request.ExpectedVersion, token)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("ApplyPersonProfile")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        people
            .MapGet(
                "/{personSlug}/history",
                (
                    string organizationSlug,
                    string personSlug,
                    IPeople service,
                    CancellationToken token
                ) => service.HistoryAsync(personSlug, token)
            )
            .WithName("GetPersonHistory")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
