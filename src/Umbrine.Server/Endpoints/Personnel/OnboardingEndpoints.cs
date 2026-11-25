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
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(personSlug, cancellationToken)
            )
            .WithName("GetOnboarding")
            .ProducesProblem(403);
        var cases = peopleWrites
            .MapGroup(path)
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(409)
            .ProducesProblem(422);
        cases
            .MapPost(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    CreateOnboardingDraft request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.CreateDraftAsync(personSlug, request, cancellationToken)
            )
            .WithName("CreateOnboardingDraft");
        cases
            .MapPut(
                "",
                (
                    string organizationSlug,
                    string personSlug,
                    ReviseOnboardingDraft request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.ReviseDraftAsync(personSlug, request, cancellationToken)
            )
            .WithName("ReviseOnboardingDraft");
        cases
            .MapPost(
                "/start",
                (
                    string organizationSlug,
                    string personSlug,
                    ChangeOnboardingState request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.StartAsync(personSlug, request, cancellationToken)
            )
            .WithName("StartOnboarding");
        cases
            .MapPost(
                "/close",
                (
                    string organizationSlug,
                    string personSlug,
                    ChangeOnboardingState request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.CloseAsync(personSlug, request, cancellationToken)
            )
            .WithName("CloseOnboarding");
        cases
            .MapPost(
                "/cancel",
                (
                    string organizationSlug,
                    string personSlug,
                    CancelOnboarding request,
                    IOnboarding service,
                    CancellationToken cancellationToken
                ) => service.CancelAsync(personSlug, request, cancellationToken)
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
                    SaveOnboardingPreset request,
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
                    SaveOnboardingPreset request,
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
