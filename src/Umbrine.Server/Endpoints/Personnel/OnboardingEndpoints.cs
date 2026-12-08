using Umbrine.Personnel.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class OnboardingEndpoints
{
    internal static void Map(
        RouteGroupBuilder organization,
        RouteGroupBuilder people,
        RouteGroupBuilder peopleWrites
    )
    {
        const string path = "/{personSlug}/onboarding";
        people
            .MapGet(
                path,
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? periodId,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken, periodId)
            )
            .WithName("GetOnboarding")
            .ProducesProblem(403);
        var cases = peopleWrites
            .MapGroup(path)
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422);
        ChecklistDraftAssistantEndpoints.MapOnboarding(people.MapGroup(path), cases);
        cases
            .MapPost(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? periodId,
                    CreateChecklistDraft request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.CreateDraftAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("CreateOnboardingDraft");
        cases
            .MapPut(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? periodId,
                    ReviseChecklistDraft request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.ReviseDraftAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("ReviseOnboardingDraft");
        cases
            .MapPost(
                "/date",
                (
                    string personSlug,
                    Guid? periodId,
                    ChangeChecklistAnchor request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.ChangeAnchorAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("ChangeAnchorOnboarding");
        cases
            .MapPost(
                "/deadlines/apply",
                (
                    string personSlug,
                    Guid? periodId,
                    ChangeChecklistState request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) =>
                    service.ApplyProposedDeadlinesAsync(
                        personSlug,
                        request,
                        cancellationToken,
                        periodId
                    )
            )
            .WithName("ApplyProposedDeadlinesOnboarding");
        cases
            .MapPost(
                "/deadlines/adjust",
                (
                    string personSlug,
                    Guid? periodId,
                    AdjustChecklistDeadline request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.AdjustDeadlineAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("AdjustDeadlineOnboarding");
        cases
            .MapPost(
                "/activities/reassign",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? periodId,
                    ReassignChecklistActivity request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.ReassignActivityAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("ReassignActivityOnboarding");
        cases
            .MapPost(
                "/start",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? periodId,
                    ChangeChecklistState request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.StartAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("StartOnboarding");
        cases
            .MapPost(
                "/close",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? periodId,
                    ChangeChecklistState request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.CloseAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("CloseOnboarding");
        cases
            .MapPost(
                "/cancel",
                (
                    string organizationSlug,
                    string personSlug,
                    Guid? periodId,
                    CancelChecklist request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.CancelAsync(personSlug, request, cancellationToken, periodId)
            )
            .WithName("CancelOnboarding");

        var onboarding = organization
            .MapGroup("/personnel/onboarding")
            .WithTags("Personnel")
            .ProducesProblem(403)
            .ProducesProblem(404);
        onboarding
            .MapGet(
                "/presets",
                (
                    string organizationSlug,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.ListPresetsAsync(cancellationToken)
            )
            .WithName("ListOnboardingPresets");
        onboarding
            .MapGet(
                "/activities/{activityId:guid}/mine",
                (
                    string organizationSlug,
                    Guid activityId,
                    IOnboardingInbox service,
                    CancellationToken cancellationToken
                ) => service.GetPendingAsync(activityId, cancellationToken)
            )
            .WithName("GetMyOnboardingActivity")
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
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.CreatePresetAsync(request, cancellationToken)
            )
            .WithName("CreateOnboardingPreset");
        writes
            .MapPut(
                "/presets/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    SaveChecklistPreset request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.RevisePresetAsync(id, request, cancellationToken)
            )
            .WithName("ReviseOnboardingPreset");
        writes
            .MapPost(
                "/activities/{activityId:guid}/complete",
                async (
                    string organizationSlug,
                    Guid activityId,
                    IOnboardingInbox service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.ConfirmExternalAsync(activityId, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("ConfirmExternalOnboardingActivity");
    }
}
