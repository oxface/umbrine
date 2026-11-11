using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal static class SkillWriteEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "",
                (string organizationSlug, ISkills service, CancellationToken cancellationToken) =>
                    service.CreateAsync(cancellationToken)
            )
            .WithName("CreateGrowthSkill");
        writes
            .MapPut(
                "/{skillSlug}/draft",
                (
                    string organizationSlug,
                    string skillSlug,
                    SaveSkillDraft request,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.SaveDraftAsync(skillSlug, request, cancellationToken)
            )
            .WithName("SaveGrowthSkillDraft");
        writes
            .MapPost(
                "/{skillSlug}/publish",
                (
                    string organizationSlug,
                    string skillSlug,
                    GrowthVersion request,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.PublishAsync(skillSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("PublishGrowthSkill");
        writes
            .MapPost(
                "/{skillSlug}/revise",
                (
                    string organizationSlug,
                    string skillSlug,
                    GrowthVersion request,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.ReviseAsync(skillSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("ReviseGrowthSkill");
        writes
            .MapPut(
                "/{skillSlug}/tags",
                (
                    string organizationSlug,
                    string skillSlug,
                    SetSkillTags request,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.SetTagsAsync(skillSlug, request, cancellationToken)
            )
            .WithName("SetGrowthSkillTags");
    }
}
