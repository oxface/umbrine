using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class PerformanceReviewRecurrenceEndpoints
{
    internal static void Map(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "/settings",
                (
                    string organizationSlug,
                    IPerformanceReviewRecurrence service,
                    CancellationToken cancellationToken
                ) => service.SettingsAsync(cancellationToken)
            )
            .WithName("GetPerformanceReviewRecurrenceSettings")
            .ProducesProblem(403);
        group
            .MapGet(
                "/assigned",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IPerformanceReviewRecurrence service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListScheduleAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListAssignedPerformanceReviewSchedule")
            .ProducesProblem(403);
        group
            .MapGet(
                "/assigned/{personSlug}",
                (
                    string organizationSlug,
                    string personSlug,
                    IPerformanceReviewRecurrence service,
                    CancellationToken cancellationToken
                ) => service.GetScheduleAsync(personSlug, cancellationToken)
            )
            .WithName("GetAssignedPerformanceReviewSchedule")
            .ProducesProblem(403)
            .ProducesProblem(404);

        PerformanceReviewMeetingEndpoints.Map(group.MapGroup("/meetings"));
        var writes = group.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPut(
                "/settings",
                (
                    string organizationSlug,
                    SavePerformanceReviewRecurrence request,
                    IPerformanceReviewRecurrence service,
                    CancellationToken cancellationToken
                ) => service.SaveSettingsAsync(request, cancellationToken)
            )
            .WithName("SavePerformanceReviewRecurrenceSettings")
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPut(
                "/assigned/{personSlug}/cadence-assignment",
                (
                    string organizationSlug,
                    string personSlug,
                    ChooseReviewCadenceAssignment request,
                    IPerformanceReviewRecurrence service,
                    CancellationToken cancellationToken
                ) => service.ChooseCadenceAssignmentAsync(personSlug, request, cancellationToken)
            )
            .WithName("ChoosePerformanceReviewCadenceAssignment")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPut(
                "/assigned/{personSlug}/first-target",
                (
                    string organizationSlug,
                    string personSlug,
                    SaveFirstPerformanceReviewTarget request,
                    IPerformanceReviewRecurrence service,
                    CancellationToken cancellationToken
                ) => service.SaveFirstTargetAsync(personSlug, request, cancellationToken)
            )
            .WithName("SaveFirstPerformanceReviewTarget")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "/assigned/{personSlug}/prepare",
                (
                    string organizationSlug,
                    string personSlug,
                    IPerformanceReviewRecurrence service,
                    CancellationToken cancellationToken
                ) => service.PrepareScheduledReviewAsync(personSlug, cancellationToken)
            )
            .WithName("PrepareScheduledPerformanceReview")
            .ProducesProblem(403)
            .ProducesProblem(404)
            .ProducesProblem(422);
    }
}
