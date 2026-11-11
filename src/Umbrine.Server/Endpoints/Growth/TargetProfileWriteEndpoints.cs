using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal static class TargetProfileWriteEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(cancellationToken)
            )
            .WithName("CreateGrowthTargetProfile");
        writes
            .MapPut(
                "/{profileSlug}/draft",
                (
                    string organizationSlug,
                    string profileSlug,
                    SaveTargetProfileDraft request,
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) => service.SaveDraftAsync(profileSlug, request, cancellationToken)
            )
            .WithName("SaveGrowthTargetProfileDraft");
        writes
            .MapPost(
                "/{profileSlug}/publish",
                (
                    string organizationSlug,
                    string profileSlug,
                    GrowthVersion request,
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) => service.PublishAsync(profileSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("PublishGrowthTargetProfile");
        writes
            .MapPost(
                "/{profileSlug}/revise",
                (
                    string organizationSlug,
                    string profileSlug,
                    GrowthVersion request,
                    ITargetProfiles service,
                    CancellationToken cancellationToken
                ) => service.ReviseAsync(profileSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("ReviseGrowthTargetProfile");
    }
}
