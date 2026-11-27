using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints;

internal static class EmployeeNotificationEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var notifications = organization
            .MapGroup("/employee/notifications/review-preparation")
            .WithTags("Employee");
        notifications
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyReviewPreparationNotifications service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListMyReviewPreparationNotifications");

        notifications
            .MapPut(
                "/read",
                async (
                    string organizationSlug,
                    ReadReviewPreparationNotification request,
                    IMyReviewPreparationNotifications service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.MarkReadAsync(request, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(404)
            .WithName("ReadMyReviewPreparationNotification");
    }
}
