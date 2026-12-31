using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Umbrine.Access;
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
            .WithMetadata(new RequestSizeLimitAttribute(SaveRequestBytes(organization)))
            .WithName("SaveOrganizationWorkingCalendar")
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
    }

    // A valid holiday serializes to at most ~1.3 KiB, even with every name character escaped;
    // the fixed part covers the time zone, working days, version and formatting.
    private static long SaveRequestBytes(IEndpointRouteBuilder endpoints) =>
        16 * 1024
        + 1536L
            * endpoints
                .ServiceProvider.GetRequiredService<IOptions<WorkingCalendarLimits>>()
                .Value.HolidaysPerOrganization;
}
