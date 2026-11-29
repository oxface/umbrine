using Umbrine.Personnel.Contracts;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class ChecklistDraftAssistantEndpoints
{
    internal static void MapOnboarding(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        reads
            .MapGet(
                "/draft-assistant",
                (
                    string personSlug,
                    Guid? periodId,
                    IChecklistDraftAssistant assistant,
                    CancellationToken token
                ) => assistant.GetAsync(personSlug, ChecklistPurpose.Onboarding, periodId, token)
            )
            .WithName("GetOnboardingDraftAssistant");
        writes
            .MapPost(
                "/draft-assistant",
                (
                    string personSlug,
                    Guid? periodId,
                    DraftChecklistActivities request,
                    IChecklistDraftAssistant assistant,
                    CancellationToken token
                ) =>
                    assistant.SendAsync(
                        personSlug,
                        ChecklistPurpose.Onboarding,
                        periodId,
                        request,
                        token
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .WithName("SendOnboardingDraftInstruction")
            .ProducesProblem(429)
            .ProducesProblem(503);
    }

    internal static void MapOffboarding(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        reads
            .MapGet(
                "/draft-assistant",
                (
                    string personSlug,
                    Guid periodId,
                    IChecklistDraftAssistant assistant,
                    CancellationToken token
                ) => assistant.GetAsync(personSlug, ChecklistPurpose.Offboarding, periodId, token)
            )
            .WithName("GetOffboardingDraftAssistant");
        writes
            .MapPost(
                "/draft-assistant",
                (
                    string personSlug,
                    Guid periodId,
                    DraftChecklistActivities request,
                    IChecklistDraftAssistant assistant,
                    CancellationToken token
                ) =>
                    assistant.SendAsync(
                        personSlug,
                        ChecklistPurpose.Offboarding,
                        periodId,
                        request,
                        token
                    )
            )
            .RequireRateLimiting(InferenceRegistration.ConcurrencyPolicy)
            .WithName("SendOffboardingDraftInstruction")
            .ProducesProblem(429)
            .ProducesProblem(503);
    }
}
