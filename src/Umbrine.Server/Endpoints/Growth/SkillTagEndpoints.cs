using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class SkillTagEndpoints
{
    internal static void Map(RouteGroupBuilder tags)
    {
        tags.MapGet(
                "",
                (
                    string organizationSlug,
                    ISkillTags service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(cancellationToken)
            )
            .WithName("ListGrowthSkillTags");
        var writes = tags.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    CreateSkillTag request,
                    ISkillTags service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(request, cancellationToken)
            )
            .WithName("CreateGrowthSkillTag");
        writes
            .MapPut(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    SaveSkillTag request,
                    ISkillTags service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(id, request, cancellationToken)
            )
            .WithName("SaveGrowthSkillTag");
    }
}
