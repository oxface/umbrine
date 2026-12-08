using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class OffboardingEndpoints
{
    internal static void Map(
        RouteGroupBuilder organization,
        RouteGroupBuilder people,
        RouteGroupBuilder peopleWrites
    )
    {
        const string path = "/{personSlug}/employment/{periodId:guid}/offboarding";
        people
            .MapGet(
                path,
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken, periodId)
            )
            .WithName("GetOffboarding")
            .ProducesProblem(403);
        var cases = peopleWrites
            .MapGroup(path)
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422);
        ChecklistDraftAssistantEndpoints.MapOffboarding(people.MapGroup(path), cases);
        cases
            .MapPost(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    CreateChecklistDraft request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.CreateDraftAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("CreateOffboardingDraft");
        cases
            .MapPut(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    ReviseChecklistDraft request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.ReviseDraftAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("ReviseOffboardingDraft");
        cases
            .MapPost(
                "/date",
                (
                    string personSlug,
                    Guid periodId,
                    ChangeChecklistAnchor request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.ChangeAnchorAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("ChangeAnchorOffboarding");
        cases
            .MapPost(
                "/deadlines/apply",
                (
                    string personSlug,
                    Guid periodId,
                    ChangeChecklistState request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposedDeadlinesAsync(
                        personSlug,
                        request,
                        cancellationToken,
                        periodId
                    )
            )
            .WithName("ApplyProposedDeadlinesOffboarding");
        cases
            .MapPost(
                "/deadlines/adjust",
                (
                    string personSlug,
                    Guid periodId,
                    AdjustChecklistDeadline request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.AdjustDeadlineAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("AdjustDeadlineOffboarding");
        cases
            .MapPost(
                "/activities/reassign",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    ReassignChecklistActivity request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.ReassignActivityAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("ReassignActivityOffboarding");
        cases
            .MapPost(
                "/start",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    ChangeChecklistState request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.StartAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("StartOffboarding");
        cases
            .MapPost(
                "/close",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    ChangeChecklistState request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.CloseAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("CloseOffboarding");
        cases
            .MapPost(
                "/cancel",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid periodId,
                    CancelChecklist request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.CancelAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("CancelOffboarding");

        var onboarding = organization
            .MapGroup("/personnel/offboarding")
            .WithTags("Personnel")
            .ProducesProblem(403)
            .ProducesProblem(404);
        onboarding
            .MapGet(
                "/presets",
                (
                    string organizationSlug,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.ListPresetsAsync(cancellationToken)
            )
            .WithName("ListOffboardingPresets");
        onboarding
            .MapGet(
                "/activities/{activityId:guid}/mine",
                (
                    string organizationSlug,
                    Guid activityId,
                    IOffboardingInbox service,
                    CancellationToken cancellationToken
                ) => service.GetPendingAsync(activityId, cancellationToken)
            )
            .WithName("GetMyOffboardingActivity")
            .ProducesProblem(404);

        var writes = onboarding
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "/presets",
                (
                    string organizationSlug,
                    SaveChecklistPreset request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.CreatePresetAsync(request, cancellationToken)
            )
            .WithName("CreateOffboardingPreset");
        writes
            .MapPut(
                "/presets/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    SaveChecklistPreset request,
                    IOffboarding service,
                    CancellationToken cancellationToken
                ) => service.RevisePresetAsync(id, request, cancellationToken)
            )
            .WithName("ReviseOffboardingPreset");
        writes
            .MapPost(
                "/activities/{activityId:guid}/complete",
                async (
                    string organizationSlug,
                    Guid activityId,
                    IOffboardingInbox service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.ConfirmExternalAsync(activityId, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("ConfirmExternalOffboardingActivity");
    }
}
