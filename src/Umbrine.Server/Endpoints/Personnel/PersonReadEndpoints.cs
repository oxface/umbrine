using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class PersonReadEndpoints
{
    internal static void Map(RouteGroupBuilder people)
    {
        people
            .MapGet(
                "/{personSlug}/skill-levels",
                (
                    string organizationSlug,
                    string personSlug,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.SkillLevelsAsync(personSlug, cancellationToken)
            )
            .WithName("GetPersonSkillLevels");
        people
            .MapGet(
                "",
                (string organizationSlug, IPeople service, CancellationToken cancellationToken) =>
                    service.ListAsync(cancellationToken)
            )
            .WithName("ListPeople")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        people
            .MapGet(
                "/{personSlug}",
                (
                    string organizationSlug,
                    string personSlug,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken)
            )
            .WithName("GetPerson")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        people
            .MapGet(
                "/{personSlug}/history",
                (
                    string organizationSlug,
                    string personSlug,
                    IPeople service,
                    CancellationToken cancellationToken
                ) => service.HistoryAsync(personSlug, cancellationToken)
            )
            .WithName("GetPersonHistory")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
