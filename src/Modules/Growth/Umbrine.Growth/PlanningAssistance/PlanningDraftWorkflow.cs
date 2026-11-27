using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Umbrine.Growth.Contracts;
using Umbrine.Inference.Authoring;

namespace Umbrine.Growth.PlanningAssistance;

internal sealed record PlanningDraftRequest(GrowthPlanningProposal Proposal);

internal enum PlanningDraftDecision
{
    Adopt = 1,
    Refine = 2,
    Discard = 3,
}

internal sealed record PlanningDraftResponse(
    PlanningDraftDecision Decision,
    PlanningDraftInput? Input = null
);

internal sealed record PlanningDraftOutcome(bool Adopted);

internal static class PlanningDraftWorkflow
{
    internal const string Version = "growth-planning-v1";
    internal const string JobProfileVersion = "growth-job-profile-v1";
    internal const string SkillTagsVersion = "growth-skill-tags-v1";

    internal static Workflow Build(IChatClient client, string model, ChatHistoryProvider history) =>
        ReviewedAgentWorkflow.Build<
            PlanningDraftInput,
            GrowthPlanningProposal,
            PlanningDraftRequest,
            PlanningDraftResponse
        >(
            Version,
            PlanningDraftAgent.Create(client, model, history),
            PlanningDraftAgent.Message,
            PlanningDraftAgent.Read,
            proposal => new(proposal),
            new Decision()
        );

    internal static Workflow BuildJobProfile(
        IChatClient client,
        string model,
        ChatHistoryProvider history
    ) =>
        ReviewedAgentWorkflow.Build<
            PlanningDraftInput,
            GrowthPlanningProposal,
            PlanningDraftRequest,
            PlanningDraftResponse
        >(
            JobProfileVersion,
            JobProfileDraftAgent.Create(client, model, history),
            PlanningDraftAgent.Message,
            JobProfileDraftAgent.Read,
            proposal => new(proposal),
            new Decision()
        );

    internal static Workflow BuildSkillTags(
        IChatClient client,
        string model,
        ChatHistoryProvider history
    ) =>
        ReviewedAgentWorkflow.Build<
            PlanningDraftInput,
            GrowthPlanningProposal,
            PlanningDraftRequest,
            PlanningDraftResponse
        >(
            SkillTagsVersion,
            SkillTagDraftAgent.Create(client, model, history),
            PlanningDraftAgent.Message,
            SkillTagDraftAgent.Read,
            proposal => new(proposal),
            new Decision()
        );

    private sealed class Decision() : Executor<PlanningDraftResponse>("draft-decision")
    {
        protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder builder) =>
            base.ConfigureProtocol(builder)
                .SendsMessage<PlanningDraftInput>()
                .YieldsOutput<PlanningDraftOutcome>();

        public override async ValueTask HandleAsync(
            PlanningDraftResponse response,
            IWorkflowContext context,
            CancellationToken cancellationToken = default
        )
        {
            if (response.Decision == PlanningDraftDecision.Refine)
                await context.SendMessageAsync(
                    response.Input
                        ?? throw new InvalidOperationException("Refinement input required."),
                    cancellationToken: cancellationToken
                );
            else if (
                response.Decision is PlanningDraftDecision.Adopt or PlanningDraftDecision.Discard
            )
                await context.YieldOutputAsync(
                    new PlanningDraftOutcome(response.Decision == PlanningDraftDecision.Adopt),
                    cancellationToken
                );
            else
                throw new InvalidOperationException("Unknown draft decision.");
        }
    }
}
