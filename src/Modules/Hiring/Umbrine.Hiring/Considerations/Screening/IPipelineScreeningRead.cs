using Umbrine.Hiring.Contracts.Considerations.Screening;

namespace Umbrine.Hiring.Considerations.Screening;

/// <summary>Reads screening state for the Workflow's application-review stage.</summary>
/// <remarks>
/// <para>
/// Requires consideration viewing authority. In addition to the owner and view-all holders it admits
/// the consideration's current Workflow coordinator, the participant the Workflow itself admits to
/// the pipeline. No other Workflow participant is admitted, and the public
/// <see cref="IScreeningDecisions"/> and brief reads keep their owner-or-view-all scope.
/// </para>
/// <para>The read has no side effects and does not need a transaction.</para>
/// </remarks>
internal interface IPipelineScreeningRead
{
    Task<ScreeningReview> GetForCoordinatorAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    );
}
