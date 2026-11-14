using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.ObjectiveAssistance;

internal sealed partial class ObjectiveAssistanceConversations
{
    async Task<ObjectiveAssistanceStatus> IMyObjectiveAssistance.StatusAsync(
        string objectiveSlug,
        ObjectiveAssistanceKind kind,
        CancellationToken cancellationToken
    ) =>
        await StatusAsync(
            await sources.OwnAsync(objectiveSlug, cancellationToken),
            OwnKind(kind),
            cancellationToken
        );

    async Task<ObjectiveAssistanceConversation?> IMyObjectiveAssistance.LatestAsync(
        string objectiveSlug,
        ObjectiveAssistanceKind kind,
        CancellationToken cancellationToken
    ) =>
        await LatestAsync(
            await sources.OwnAsync(objectiveSlug, cancellationToken),
            OwnKind(kind),
            cancellationToken
        );

    async Task<ObjectiveAssistanceConversation> IMyObjectiveAssistance.GenerateAsync(
        string objectiveSlug,
        ObjectiveAssistanceKind kind,
        GenerateObjectiveAssistance request,
        CancellationToken cancellationToken
    ) =>
        await GenerateAsync(
            await sources.OwnAsync(objectiveSlug, cancellationToken),
            OwnKind(kind),
            request,
            cancellationToken
        );

    async Task<ObjectiveAssistanceConversation> IMyObjectiveAssistance.RefineAsync(
        string objectiveSlug,
        Guid conversationId,
        RefineObjectiveAssistance request,
        CancellationToken cancellationToken
    ) =>
        await RefineAsync(
            await sources.OwnAsync(objectiveSlug, cancellationToken),
            conversationId,
            request,
            cancellationToken
        );

    async Task<ObjectiveAssistanceApplication> IMyObjectiveAssistance.ApplyAsync(
        string objectiveSlug,
        Guid conversationId,
        ApplyObjectiveAssistance request,
        CancellationToken cancellationToken
    ) =>
        await ApplyAsync(
            await sources.OwnAsync(objectiveSlug, cancellationToken),
            conversationId,
            request,
            cancellationToken
        );

    async Task<ObjectiveAssistanceConversation> IMyObjectiveAssistance.DiscardAsync(
        string objectiveSlug,
        Guid conversationId,
        long conversationVersion,
        CancellationToken cancellationToken
    ) =>
        await DiscardAsync(
            await sources.OwnAsync(objectiveSlug, cancellationToken),
            conversationId,
            conversationVersion,
            cancellationToken
        );

    async Task<IReadOnlyList<AppliedObjectiveAssistance>> IMyObjectiveAssistance.ResultsAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    ) =>
        await ResultsAsync(
            await sources.OwnAsync(objectiveSlug, cancellationToken),
            cancellationToken
        );

    async Task<ObjectiveAssistanceStatus> IAssignedObjectiveAssistance.StatusAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    ) =>
        await StatusAsync(
            await sources.AssignedAsync(objectiveSlug, cancellationToken),
            ObjectiveAssistanceKind.SubmittedClaim,
            cancellationToken
        );

    async Task<ObjectiveAssistanceConversation?> IAssignedObjectiveAssistance.LatestAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    ) =>
        await LatestAsync(
            await sources.AssignedAsync(objectiveSlug, cancellationToken),
            ObjectiveAssistanceKind.SubmittedClaim,
            cancellationToken
        );

    async Task<ObjectiveAssistanceConversation> IAssignedObjectiveAssistance.GenerateAsync(
        string objectiveSlug,
        GenerateObjectiveAssistance request,
        CancellationToken cancellationToken
    ) =>
        await GenerateAsync(
            await sources.AssignedAsync(objectiveSlug, cancellationToken),
            ObjectiveAssistanceKind.SubmittedClaim,
            request,
            cancellationToken
        );

    async Task<ObjectiveAssistanceConversation> IAssignedObjectiveAssistance.RefineAsync(
        string objectiveSlug,
        Guid conversationId,
        RefineObjectiveAssistance request,
        CancellationToken cancellationToken
    ) =>
        await RefineAsync(
            await sources.AssignedAsync(objectiveSlug, cancellationToken),
            conversationId,
            request,
            cancellationToken
        );

    async Task<ObjectiveAssistanceApplication> IAssignedObjectiveAssistance.ApplyAsync(
        string objectiveSlug,
        Guid conversationId,
        ApplyObjectiveAssistance request,
        CancellationToken cancellationToken
    ) =>
        await ApplyAsync(
            await sources.AssignedAsync(objectiveSlug, cancellationToken),
            conversationId,
            request,
            cancellationToken
        );

    async Task<ObjectiveAssistanceConversation> IAssignedObjectiveAssistance.DiscardAsync(
        string objectiveSlug,
        Guid conversationId,
        long conversationVersion,
        CancellationToken cancellationToken
    ) =>
        await DiscardAsync(
            await sources.AssignedAsync(objectiveSlug, cancellationToken),
            conversationId,
            conversationVersion,
            cancellationToken
        );

    async Task<IReadOnlyList<AppliedObjectiveAssistance>> IAssignedObjectiveAssistance.ResultsAsync(
        string objectiveSlug,
        CancellationToken cancellationToken
    ) =>
        await ResultsAsync(
            await sources.AssignedAsync(objectiveSlug, cancellationToken),
            cancellationToken
        );

    async Task<IReadOnlyList<AppliedObjectiveAssistance>> ISharedObjectiveAssistance.ResultsAsync(
        string personSlug,
        string objectiveSlug,
        CancellationToken cancellationToken
    )
    {
        await shared.GetAsync(personSlug, objectiveSlug, cancellationToken);
        var objective = await db
            .RoadmapObjectives.AsNoTracking()
            .SingleAsync(x => x.Slug == objectiveSlug, cancellationToken);
        return await ResultsAsync(objective, cancellationToken);
    }

    private static ObjectiveAssistanceKind OwnKind(ObjectiveAssistanceKind kind) =>
        kind is ObjectiveAssistanceKind.Objective or ObjectiveAssistanceKind.Completion
            ? kind
            : throw new GrowthValidationException("growth.assistance.kind-invalid");
}
