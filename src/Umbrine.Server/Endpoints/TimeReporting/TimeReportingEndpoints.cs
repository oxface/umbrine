using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Inference.Allowance;
using Umbrine.Server.Http;
using Umbrine.TimeReporting;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.Server.Endpoints.TimeReporting;

internal static partial class TimeReportingEndpoints
{
    internal static IServiceCollection AddTimeReportingHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<TimeReportingExceptionHandler>();
        services
            .AddOptions<OvertimeRequestLimits>()
            .BindConfiguration("TimeReporting:OvertimeRequestLimits");
        return services.AddTimeReportingModule(connectionString);
    }

    internal static void Map(RouteGroupBuilder organization)
    {
        var time = organization
            .MapGroup("/time-reporting")
            .WithTags("Time Reporting")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        var writes = time.MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        MapReads(time);
        MapCoverage(time);
        MapMonthClosure(writes);
        MapAbsenceReconciliation(time, writes);
        MapOvertime(time.MapGroup("/overtime"), writes.MapGroup("/overtime"));
        MapSettings(time, writes);
        var months = writes.MapGroup("/months/{month}");
        MapDrafting(time.MapGroup("/months/{month}/assistant"), months.MapGroup("/assistant"));
        MapOwnWrites(months);
        MapAdjustments(months);
        MapReviewWrites(writes.MapGroup("/reviews"));
    }

    private static void MapMonthClosure(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "/coverage/people/{personId:guid}/months/{month}/close",
                (
                    string organizationSlug,
                    Guid personId,
                    DateOnly month,
                    CloseReportingMonth request,
                    IReportingMonthClosure service,
                    CancellationToken cancellationToken
                ) => service.CloseAsync(personId, month, request, cancellationToken)
            )
            .WithName("CloseReportingMonth")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private static void MapReads(RouteGroupBuilder time)
    {
        time.MapGet(
                "/months/current",
                (
                    string organizationSlug,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.GetMyMonthAsync(null, cancellationToken)
            )
            .WithName("GetCurrentTimeReportingMonth")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        time.MapGet(
                "/months/{month}",
                (
                    string organizationSlug,
                    DateOnly month,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.GetMyMonthAsync(month, cancellationToken)
            )
            .WithName("GetTimeReportingMonth")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        time.MapGet(
                "/work-options/{workDate}",
                (
                    string organizationSlug,
                    DateOnly workDate,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ListMyWorkOptionsAsync(workDate, cancellationToken)
            )
            .WithName("ListTimeReportingWorkOptions")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        time.MapGet(
                "/reviews/{month}",
                (
                    string organizationSlug,
                    DateOnly month,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ListProjectReviewsAsync(month, cancellationToken)
            )
            .WithName("ListTimeReportingProjectReviews")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private static void MapOwnWrites(RouteGroupBuilder month)
    {
        month
            .MapPost(
                "/entries",
                async (
                    string organizationSlug,
                    DateOnly month,
                    CreateTimeEntry request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) =>
                    TypedResults.Created(
                        (string?)null,
                        await service.CreateDraftAsync(month, request, cancellationToken)
                    )
            )
            .WithName("CreateTimeReportingDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        month
            .MapPut(
                "/entries/{entryId:guid}",
                (
                    string organizationSlug,
                    DateOnly month,
                    Guid entryId,
                    ReviseTimeEntry request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ReviseDraftAsync(month, entryId, request, cancellationToken)
            )
            .WithName("ReviseTimeReportingDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        month
            .MapDelete(
                "/entries/{entryId:guid}",
                async (
                    string organizationSlug,
                    DateOnly month,
                    Guid entryId,
                    long expectedVersion,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.DiscardDraftAsync(
                        month,
                        entryId,
                        expectedVersion,
                        cancellationToken
                    );
                    return TypedResults.NoContent();
                }
            )
            .WithName("DiscardTimeReportingDraft")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        month
            .MapPost(
                "/submit",
                (
                    string organizationSlug,
                    DateOnly month,
                    TimeEntryBatch request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.SubmitEntriesAsync(month, request, cancellationToken)
            )
            .WithName("SubmitTimeReportingEntries")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        month
            .MapPost(
                "/confirm",
                (
                    string organizationSlug,
                    DateOnly month,
                    TimeEntryBatch request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ConfirmProvisionalWorkAsync(month, request, cancellationToken)
            )
            .WithName("ConfirmTimeReportingProvisionalWork")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private static void MapReviewWrites(RouteGroupBuilder review)
    {
        review
            .MapPost(
                "/approve",
                (
                    string organizationSlug,
                    TimeEntryBatch request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ApproveEntriesAsync(request, cancellationToken)
            )
            .WithName("ApproveTimeReportingEntries")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        review
            .MapPost(
                "/{entryId:guid}/approve",
                (
                    string organizationSlug,
                    Guid entryId,
                    ApproveTimeEntry request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ApproveEntryAsync(entryId, request, cancellationToken)
            )
            .WithName("ApproveTimeReportingEntry")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        review
            .MapPost(
                "/{entryId:guid}/return",
                (
                    string organizationSlug,
                    Guid entryId,
                    ReturnTimeEntry request,
                    ITimeReporting service,
                    CancellationToken cancellationToken
                ) => service.ReturnEntryAsync(entryId, request, cancellationToken)
            )
            .WithName("ReturnTimeReportingEntry")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private sealed class TimeReportingExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext context,
            Exception exception,
            CancellationToken cancellationToken
        )
        {
            (int Status, string Code)? problem = exception switch
            {
                TimeEntryNotFoundException => (404, "time-reporting.entry.not-found"),
                OvertimeNotFoundException => (404, "time-reporting.overtime.not-found"),
                OvertimeConflictException => (409, "time-reporting.overtime.conflict"),
                TimeEntryConflictException => (409, "time-reporting.entry.conflict"),
                TimeEntryDraftConflictException => (409, "time-reporting.assistant.conflict"),
                TimeEntryDraftUnavailableException => (503, "inference.failed"),
                InferenceAllowanceException failure => (
                    failure.Code == "inference.input-too-large" ? 422 : 429,
                    failure.Code
                ),
                ReportingMonthClosedException => (409, "time-reporting.month.closed"),
                ReportingMonthNotReadyException => (409, "time-reporting.month.not-ready"),
                ReportingPersonNotFoundException => (404, "time-reporting.person.not-found"),
                TimeReportingSettingsConflictException => (409, "time-reporting.settings.conflict"),
                TimeReportingLinkRequiredException => (
                    403,
                    "time-reporting.linked-person-required"
                ),
                TimeReportingValidationException validation => (422, validation.Code),
                _ => null,
            };
            if (problem is not { } error)
                return false;

            await Results
                .Problem(
                    statusCode: error.Status,
                    title: error.Code,
                    type: $"urn:umbrine:problem:{error.Code}"
                )
                .ExecuteAsync(context);

            return true;
        }
    }
}
