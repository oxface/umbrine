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
            .MapPost(
                "/{skillSlug}/archive",
                (
                    string organizationSlug,
                    string skillSlug,
                    GrowthVersion request,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.ArchiveAsync(skillSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("ArchiveGrowthSkill");
        writes
            .MapPost(
                "/{skillSlug}/restore",
                (
                    string organizationSlug,
                    string skillSlug,
                    GrowthVersion request,
                    ISkills service,
                    CancellationToken cancellationToken
                ) => service.RestoreAsync(skillSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("RestoreGrowthSkill");
        writes
            .MapDelete(
                "/{skillSlug}",
                async (
                    string organizationSlug,
                    string skillSlug,
                    long expectedVersion,
                    ISkills service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.DeleteAsync(skillSlug, expectedVersion, cancellationToken);
                    return Results.NoContent();
                }
            )
            .WithName("DeleteGrowthSkill");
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
