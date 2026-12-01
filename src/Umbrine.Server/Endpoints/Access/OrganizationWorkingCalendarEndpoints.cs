using Umbrine.Access.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class OrganizationWorkingCalendarEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var calendar = organization.MapGroup("/working-calendar");
        calendar
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IOrganizationAccess access,
                    CancellationToken cancellationToken
                ) => access.GetWorkingCalendarAsync(cancellationToken)
            )
            .WithName("GetOrganizationWorkingCalendar")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        calendar
            .MapGet(
                "/configuration",
                (
                    string organizationSlug,
                    IOrganizationAccess access,
                    CancellationToken cancellationToken
                ) => access.GetWorkingCalendarConfigurationAsync(cancellationToken)
            )
            .WithName("GetOrganizationWorkingCalendarConfiguration")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        calendar
            .MapPut(
                "",
                (
                    string organizationSlug,
                    SaveWorkingCalendar request,
                    IOrganizationAccess access,
                    CancellationToken cancellationToken
                ) => access.SaveWorkingCalendarAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("SaveOrganizationWorkingCalendar")
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
    }
}
