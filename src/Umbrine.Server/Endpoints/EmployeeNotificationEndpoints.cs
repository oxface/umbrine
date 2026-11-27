using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints;

internal static class EmployeeNotificationEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var notifications = organization
            .MapGroup("/employee/notifications/performance-reviews")
            .WithTags("Employee");
        notifications
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyReviewNotifications service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListMyReviewNotifications");

        notifications
            .MapPut(
                "/read",
                async (
                    string organizationSlug,
                    ReviewNotificationKey request,
                    IMyReviewNotifications service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.MarkReadAsync(request, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(404)
            .WithName("ReadMyReviewNotification");
    }
}
