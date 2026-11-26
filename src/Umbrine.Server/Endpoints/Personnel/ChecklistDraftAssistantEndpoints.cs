using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class ChecklistDraftAssistantEndpoints
{
    internal static void MapOnboarding(RouteGroupBuilder reads, RouteGroupBuilder writes)
    {
        reads
            .MapGet(
                "/draft-assistant",
                (string personSlug, IChecklistDraftAssistant assistant, CancellationToken token) =>
                    assistant.GetAsync(personSlug, null, token)
            )
            .WithName("GetOnboardingDraftAssistant");
        writes
            .MapPost(
                "/draft-assistant",
                (
                    string personSlug,
                    DraftChecklistActivities request,
                    IChecklistDraftAssistant assistant,
                    CancellationToken token
                ) => assistant.SendAsync(personSlug, null, request, token)
            )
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
                ) => assistant.GetAsync(personSlug, periodId, token)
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
                ) => assistant.SendAsync(personSlug, periodId, request, token)
            )
            .WithName("SendOffboardingDraftInstruction")
            .ProducesProblem(429)
            .ProducesProblem(503);
    }
}
