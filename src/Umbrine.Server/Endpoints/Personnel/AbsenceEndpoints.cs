using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class AbsenceEndpoints
{
    internal static void Map(
        RouteGroupBuilder organization,
        RouteGroupBuilder people,
        RouteGroupBuilder personWrites
    )
    {
        people
            .MapGet(
                "/{personSlug}/absences",
                (
                    string organizationSlug,
                    string personSlug,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(personSlug, cancellationToken)
            )
            .WithName("ListPersonAbsences")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        var records = organization
            .MapGroup("/personnel/absences")
            .WithTags("Personnel absence")
            .ProducesProblem(404);
        records
            .MapGet(
                "/workspace",
                (
                    string organizationSlug,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.GetWorkspaceAsync(cancellationToken)
            )
            .WithName("GetLeaveWorkspace")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        records
            .MapGet(
                "/request-options",
                (
                    string organizationSlug,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.GetRequestOptionsAsync(cancellationToken)
            )
            .WithName("GetLeaveRequestOptions")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        records
            .MapGet(
                "/approver-suggestions",
                (
                    string organizationSlug,
                    DateOnly startOn,
                    DateOnly endOn,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.ListApproverSuggestionsAsync(startOn, endOn, cancellationToken)
            )
            .WithName("ListLeaveApproverSuggestions")
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .ProducesProblem(422);
        records
            .MapGet(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(id, cancellationToken)
            )
            .WithName("GetPersonnelAbsence")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        records
            .MapGet(
                "/{id:guid}/assigned-action",
                (
                    string organizationSlug,
                    Guid id,
                    ILeaveInbox service,
                    CancellationToken cancellationToken
                ) => service.GetDetailsAsync(id, cancellationToken)
            )
            .WithName("GetLeaveInboxDetails")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        var writes = records
            .MapGroup("/{id:guid}")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        MapAvailability(records);
        MapRecording(personWrites, writes);
        MapDecisions(writes);
    }

    private static void MapAvailability(RouteGroupBuilder records)
    {
        records
            .MapGet(
                "/availability/working-calendar",
                (
                    string organizationSlug,
                    Guid? colleagueId,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.GetAvailabilityCalendarAsync(colleagueId, cancellationToken)
            )
            .WithName("GetPersonnelAvailabilityCalendar")
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .ProducesProblem(403);
        var colleagues = records.MapGroup("/availability/colleagues");
        colleagues
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.ListAvailabilityColleaguesAsync(cancellationToken)
            )
            .WithName("ListAvailabilityColleagues")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        colleagues
            .MapGet(
                "/{personId:guid}",
                (
                    string organizationSlug,
                    Guid personId,
                    DateOnly month,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.ListColleagueAvailabilityAsync(personId, month, cancellationToken)
            )
            .WithName("ListColleagueAvailability")
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .ProducesProblem(403)
            .ProducesProblem(422);
    }

    private static void MapRecording(RouteGroupBuilder personWrites, RouteGroupBuilder writes)
    {
        var creation = personWrites
            .MapGroup("/{personSlug}/absences")
            .ProducesProblem(400)
            .ProducesProblem(422);
        creation
            .MapPost(
                "/leave",
                (
                    string organizationSlug,
                    string personSlug,
                    RequestLeave request,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.RequestLeaveAsync(personSlug, request, cancellationToken)
            )
            .WithName("RequestPersonnelLeave");
        creation
            .MapPost(
                "/sickness",
                (
                    string organizationSlug,
                    string personSlug,
                    ReportSickness request,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.ReportSicknessAsync(personSlug, request, cancellationToken)
            )
            .WithName("ReportPersonnelSickness");
        writes
            .MapPut(
                "/sickness",
                (
                    string organizationSlug,
                    Guid id,
                    CorrectSickness request,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.CorrectSicknessAsync(id, request, cancellationToken)
            )
            .WithName("CorrectPersonnelSickness");
    }

    private static void MapDecisions(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "/leave-decision",
                (
                    string organizationSlug,
                    Guid id,
                    DecideLeave request,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.DecideLeaveAsync(id, request, cancellationToken)
            )
            .WithName("DecidePersonnelLeave");
        writes
            .MapPost(
                "/coverage-decision",
                (
                    string organizationSlug,
                    Guid id,
                    DecideAbsence request,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.DecideCoverageAsync(id, request, cancellationToken)
            )
            .WithName("DecidePersonnelLeaveCoverage");
        writes
            .MapPut(
                "/coverer",
                (
                    string organizationSlug,
                    Guid id,
                    ChangeLeaveCoverer request,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.ChangeLeaveCovererAsync(id, request, cancellationToken)
            )
            .WithName("ChangePersonnelLeaveCoverer");
        writes
            .MapPost(
                "/cancel",
                (
                    string organizationSlug,
                    Guid id,
                    CancelLeave request,
                    IPersonnelAbsences service,
                    CancellationToken cancellationToken
                ) => service.CancelLeaveAsync(id, request, cancellationToken)
            )
            .WithName("CancelPersonnelLeave");
    }
}
