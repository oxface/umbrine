using Umbrine.Hiring.Contracts.Workflows;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class HiringPipelineEndpoints
{
    internal static void Map(RouteGroupBuilder considerations, RouteGroupBuilder writes)
    {
        considerations
            .MapGet(
                "/pipeline-members",
                (
                    string organizationSlug,
                    IHiringPipeline pipeline,
                    CancellationToken cancellationToken
                ) => pipeline.ListMembersAsync(cancellationToken)
            )
            .WithName("ListHiringWorkflowMembers");
        considerations
            .MapGet(
                "/{considerationSlug}/pipeline",
                async (
                    string organizationSlug,
                    string considerationSlug,
                    IHiringPipeline pipeline,
                    CancellationToken cancellationToken
                ) => TypedResults.Ok(await pipeline.GetAsync(considerationSlug, cancellationToken))
            )
            .WithName("GetHiringPipeline");
        writes
            .MapPost(
                "/{considerationSlug}/pipeline",
                (
                    string organizationSlug,
                    string considerationSlug,
                    BeginHiringPipeline request,
                    IHiringPipeline pipeline,
                    CancellationToken cancellationToken
                ) =>
                    pipeline.BeginAsync(
                        considerationSlug,
                        request.TemplateRevision,
                        request.PlanVersion,
                        cancellationToken
                    )
            )
            .WithName("BeginHiringPipeline");
        writes
            .MapPut(
                "/{considerationSlug}/pipeline/assignment",
                (
                    string organizationSlug,
                    string considerationSlug,
                    AssignHiringStage request,
                    IHiringPipeline pipeline,
                    CancellationToken cancellationToken
                ) => pipeline.AssignAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("AssignHiringPipelineStage");
        writes
            .MapPost(
                "/{considerationSlug}/pipeline/actions",
                (
                    string organizationSlug,
                    string considerationSlug,
                    RecordHiringPipelineAction request,
                    IHiringPipeline pipeline,
                    CancellationToken cancellationToken
                ) => pipeline.RecordAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("RecordHiringPipelineAction");
        considerations
            .MapGet(
                "/{considerationSlug}/hire-handoff",
                async (
                    string organizationSlug,
                    string considerationSlug,
                    IHiringEmploymentHandoffs handoffs,
                    CancellationToken cancellationToken
                ) => TypedResults.Ok(await handoffs.GetAsync(considerationSlug, cancellationToken))
            )
            .WithName("GetHiringEmploymentHandoff");
        writes
            .MapPost(
                "/{considerationSlug}/hire-handoff",
                (
                    string organizationSlug,
                    string considerationSlug,
                    ApplyHireEmploymentHandoff request,
                    IHiringEmploymentHandoffs handoffs,
                    CancellationToken cancellationToken
                ) => handoffs.ApplyAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("ApplyHiringEmploymentHandoff");
    }

    internal sealed record BeginHiringPipeline(int TemplateRevision, long PlanVersion);
}
