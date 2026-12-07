using Microsoft.Agents.AI.Workflows;
using Umbrine.Hiring.Contracts.Authoring;

namespace Umbrine.Hiring.Authoring;

/// <summary>Native typed decision routing shared by Hiring authoring graphs.</summary>
/// <remarks>The owning graph stores its proposal under "proposal" in stateScope and owns input preparation,
/// authorization and business adoption. Accept yields and sends its outcome; graphs that continue after Apply
/// explicitly wire that message to their review-request node. Refine forwards a complete current input.
/// MAF owns scheduling, pending requests and checkpoint durability.</remarks>
internal sealed class AuthoringReviewExecutor<TInput, TProposal>(string id, string stateScope)
    : Executor<AuthoringReviewResponse<TInput>>(id)
    where TInput : class
    where TProposal : class
{
    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        base.ConfigureProtocol(protocolBuilder)
            .SendsMessage<TInput>()
            .SendsMessage<AuthoringReviewOutcome<TProposal>>()
            .YieldsOutput<AuthoringReviewOutcome<TProposal>>();

    public override async ValueTask HandleAsync(
        AuthoringReviewResponse<TInput> response,
        IWorkflowContext context,
        CancellationToken cancellationToken = default
    )
    {
        var proposal = await context.ReadStateAsync<TProposal>(
            "proposal",
            stateScope,
            cancellationToken
        ) ?? throw new InvalidOperationException("No proposal is awaiting review.");
        switch (response.Decision)
        {
            case AuthoringReviewDecision.Accept:
                var accepted = new AuthoringReviewOutcome<TProposal>(true, proposal);
                await context.YieldOutputAsync(accepted, cancellationToken);
                await context.SendMessageAsync(accepted, cancellationToken: cancellationToken);
                break;
            case AuthoringReviewDecision.Discard:
                await context.YieldOutputAsync(
                    new AuthoringReviewOutcome<TProposal>(false),
                    cancellationToken
                );
                break;
            case AuthoringReviewDecision.Refine:
                var input = response.Input
                    ?? throw new ArgumentException("Refinement input is required.");
                await context.SendMessageAsync(input, cancellationToken: cancellationToken);
                break;
            default:
                throw new ArgumentException("Unknown authoring review decision.");
        }
    }
}
