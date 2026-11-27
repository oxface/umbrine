using System.Security.Claims;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;

namespace Umbrine.Workforce;

internal static class OrganizationAvailabilityEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var availability = organization.MapGroup("/availability");
        availability
            .MapGet(
                "",
                (
                    string slug,
                    HttpContext context,
                    IOrganizationAvailabilityAdministration administration,
                    CancellationToken cancellationToken
                ) => administration.GetAsync(OrganizationId(context), cancellationToken)
            )
            .WithName("GetOperationsOrganizationAvailability");
        availability
            .MapPut(
                "",
                (
                    string slug,
                    HttpContext context,
                    ChangeOrganizationAvailability change,
                    IOrganizationAvailabilityAdministration administration,
                    CancellationToken cancellationToken
                ) =>
                    administration.ChangeAsync(
                        OrganizationId(context),
                        change,
                        new(
                            context.User.FindFirstValue("iss")!,
                            context.User.FindFirstValue("sub")!,
                            context.User.FindFirstValue("name")
                                ?? context.User.FindFirstValue("sub")!
                        ),
                        cancellationToken
                    )
            )
            .RequireAuthorization(StaffAuthentication.ManageAvailability)
            .AddEndpointFilter<ValidateStaffAntiforgery>()
            .WithName("ChangeOperationsOrganizationAvailability")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        availability
            .MapGet(
                "/history",
                (
                    string slug,
                    int? pageIndex,
                    int? pageSize,
                    HttpContext context,
                    IOrganizationAvailabilityAdministration administration,
                    CancellationToken cancellationToken
                ) =>
                    administration.HistoryAsync(
                        OrganizationId(context),
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListOperationsOrganizationAvailabilityHistory");
    }

    private static Guid OrganizationId(HttpContext context) =>
        ((OperationsOrganization)context.Items[typeof(OperationsOrganization)]!).Id;
}
