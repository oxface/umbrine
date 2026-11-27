using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class PerformanceReviewMeetingEndpoints
{
    internal static void Map(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "",
                (
                    string organizationSlug,
                    DateOnly? month,
                    IPerformanceReviewMeetings service,
                    CancellationToken cancellationToken
                ) => service.CalendarAsync(month, cancellationToken)
            )
            .WithName("GetPerformanceReviewMeetingCalendar")
            .ProducesProblem(403);

        var writes = group.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "/preview",
                (
                    string organizationSlug,
                    PreviewReviewMeetings request,
                    IPerformanceReviewMeetings service,
                    CancellationToken cancellationToken
                ) => service.PreviewMeetingsAsync(request, cancellationToken)
            )
            .WithName("PreviewPerformanceReviewMeetings")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(422);
        writes
            .MapPut(
                "",
                (
                    string organizationSlug,
                    SaveReviewMeetings request,
                    IPerformanceReviewMeetings service,
                    CancellationToken cancellationToken
                ) => service.SaveMeetingsAsync(request, cancellationToken)
            )
            .WithName("SavePerformanceReviewMeetings")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
    }
}
