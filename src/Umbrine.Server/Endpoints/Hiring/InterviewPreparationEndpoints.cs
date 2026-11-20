using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Considerations.Preparation;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewPreparationEndpoints
{
    internal static void Map(RouteGroupBuilder considerations, RouteGroupBuilder writes)
    {
        InterviewPreparationConversationEndpoints.Map(considerations, writes);
        considerations
            .MapGet(
                "/{considerationSlug}/interview-preparation",
                (
                    string organizationSlug,
                    string considerationSlug,
                    IInterviewPreparationService service,
                    CancellationToken cancellationToken,
                    int activityKey = 0
                ) => service.GetAsync(considerationSlug, cancellationToken, activityKey)
            )
            .WithName("GetInterviewPreparation");
        considerations
            .MapGet(
                "/{considerationSlug}/interview-preparation/materials",
                (
                    string organizationSlug,
                    string considerationSlug,
                    string sectionKey,
                    Guid personId,
                    [AsParameters] PageRequest page,
                    IInterviewPreparationService service,
                    CancellationToken cancellationToken,
                    string? search = null,
                    int activityKey = 0
                ) =>
                    service.ListMaterialsAsync(
                        considerationSlug,
                        sectionKey,
                        personId,
                        page,
                        search,
                        cancellationToken,
                        activityKey
                    )
            )
            .WithName("ListInterviewPreparationMaterials");
        writes
            .MapPut(
                "/{considerationSlug}/interview-preparation",
                (
                    string organizationSlug,
                    string considerationSlug,
                    SaveInterviewPreparation request,
                    IInterviewPreparationService service,
                    CancellationToken cancellationToken,
                    int activityKey = 0
                ) => service.SaveAsync(considerationSlug, request, cancellationToken, activityKey)
            )
            .WithName("SaveInterviewPreparation");
    }
}
