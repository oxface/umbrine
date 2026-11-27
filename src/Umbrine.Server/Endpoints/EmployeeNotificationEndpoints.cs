using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints;

internal static class EmployeeNotificationEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var notifications = organization.MapGroup("/employee/notifications").WithTags("Employee");
        notifications
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyGrowthNotifications growth,
                    IMyLeaveNotifications leave,
                    IMyProbationNotifications probation,
                    CancellationToken cancellationToken
                ) =>
                    EmployeeNotifications.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        growth,
                        leave,
                        probation,
                        cancellationToken
                    )
            )
            .WithName("ListMyEmployeeNotifications");

        MapGrowth(notifications.MapGroup("/growth"));
        MapLeave(notifications.MapGroup("/leave"));
        notifications
            .MapPut(
                "/probation/read",
                async (
                    string organizationSlug,
                    ProbationNotificationKey request,
                    IMyProbationNotifications service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.MarkReadAsync(request, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(404)
            .WithName("ReadMyProbationNotification");
    }

    private static void MapGrowth(RouteGroupBuilder notifications)
    {
        notifications
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyGrowthNotifications service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListMyGrowthNotifications");

        notifications
            .MapPut(
                "/read",
                async (
                    string organizationSlug,
                    GrowthNotificationKey request,
                    IMyGrowthNotifications service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.MarkReadAsync(request, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(404)
            .WithName("ReadMyGrowthNotification");
    }

    private static void MapLeave(RouteGroupBuilder notifications)
    {
        notifications
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyLeaveNotifications service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListMyLeaveNotifications");

        notifications
            .MapPut(
                "/read",
                async (
                    string organizationSlug,
                    LeaveNotificationKey request,
                    IMyLeaveNotifications service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.MarkReadAsync(request, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(404)
            .WithName("ReadMyLeaveNotification");
    }
}
