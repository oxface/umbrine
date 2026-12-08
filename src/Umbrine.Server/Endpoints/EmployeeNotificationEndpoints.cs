using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;
using Umbrine.Server.Notifications;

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
                    IMyChecklistNotifications checklists,
                    WorkflowNotices workflow,
                    CancellationToken cancellationToken
                ) =>
                    EmployeeNotifications.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        growth,
                        leave,
                        probation,
                        checklists,
                        workflow,
                        cancellationToken
                    )
            )
            .WithName("ListMyEmployeeNotifications");

        MapPreferences(notifications.MapGroup("/preferences"));
        MapGrowth(notifications.MapGroup("/growth"));
        MapLeave(notifications.MapGroup("/leave"));
        MapChecklist(notifications.MapGroup("/checklists"));
        notifications
            .MapPut(
                "/workflow/read",
                async (
                    string organizationSlug,
                    EmployeeWorkflowNoticeKey key,
                    WorkflowNotices service,
                    CancellationToken cancellationToken
                ) =>
                {
                    if (key.ToKey() is not { } occurrence)
                        return Results.BadRequest();

                    return await service.MarkReadAsync(occurrence, cancellationToken)
                        ? Results.NoContent()
                        : Results.NotFound();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .Produces(204)
            .Produces(400)
            .Produces(404)
            .WithName("ReadMyWorkflowNotice");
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

    private static void MapPreferences(RouteGroupBuilder preferences)
    {
        preferences
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IWorkflowEmailPreferences service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(cancellationToken)
            )
            .WithName("GetWorkflowEmailPreference");
        preferences
            .MapPut(
                "",
                (
                    string organizationSlug,
                    WorkflowEmailPreference request,
                    IWorkflowEmailPreferences service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("SaveWorkflowEmailPreference");
    }

    private static void MapChecklist(RouteGroupBuilder notifications)
    {
        notifications
            .MapPut(
                "/read",
                async (
                    string organizationSlug,
                    ChecklistNotificationKey request,
                    IMyChecklistNotifications service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.MarkReadAsync(request, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(404)
            .WithName("ReadMyChecklistNotification");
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
