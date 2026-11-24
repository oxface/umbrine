using Umbrine.TimeReporting.Contracts;

namespace Umbrine.TimeReporting;

/// <summary>A balanced correction whose project decisions apply together for the current revision.</summary>
internal sealed class WorkReallocation
{
    private WorkReallocation(WorkEntry source, WorkEntry destination)
    {
        if (source.Status != destination.Status || source.Id == destination.Id)
            throw new InvalidOperationException(
                "Both reallocation parts must have the same lifecycle."
            );

        EnsureBalanced(source.Details, destination.Details);
        Source = source;
        Destination = destination;
    }

    internal WorkEntry Source { get; private set; }
    internal WorkEntry Destination { get; private set; }

    internal static WorkReallocation Restore(WorkEntry source, WorkEntry destination) =>
        new(source, destination);

    internal static WorkReallocation Draft(
        Guid sourceId,
        Guid destinationId,
        WorkEntryDetails source,
        WorkEntryDetails destination,
        ReportingActor reporter
    ) => new(new(sourceId, source, reporter), new(destinationId, destination, reporter));

    internal void Revise(
        WorkEntryDetails source,
        WorkEntryDetails destination,
        ReportingActor reporter
    )
    {
        EnsureBalanced(source, destination);
        if (
            source.OriginalEntryId != Source.Details.OriginalEntryId
            || source.WorkDate != Source.Details.WorkDate
            || source.Attribution != Source.Details.Attribution
        )
            throw new InvalidOperationException("A reallocation must retain its original work.");

        if (Source.Details == source && Destination.Details == destination)
            return;

        // Advance both versions even if only the destination attribution changed.
        Source = Source.RecordRevision(source, reporter);
        Destination = Destination.RecordRevision(destination, reporter);
    }

    internal void EnsureDiscardable()
    {
        if (Source.Status != WorkEntryStatus.Draft)
            throw new InvalidOperationException("Only a reallocation draft can be discarded.");
    }

    internal void Submit(DateOnly today, ReportingActor reporter)
    {
        Source = Source.Submit(today, reporter);
        Destination = Destination.Submit(today, reporter);
    }

    internal void ApproveProject(Guid projectId, ReportingActor reviewer)
    {
        var reviewsSource = Source.Details.Attribution.ProjectId == projectId;
        var reviewsDestination = Destination.Details.Attribution.ProjectId == projectId;
        if (!reviewsSource && !reviewsDestination)
            throw new InvalidOperationException(
                "Only affected projects can review a reallocation."
            );

        if (reviewsSource)
            Source = Source.RecordReallocationPartApproval(reviewer);

        if (reviewsDestination)
            Destination = Destination.RecordReallocationPartApproval(reviewer);

        if (
            Source.HasCurrentReallocationPartApproval
            && Destination.HasCurrentReallocationPartApproval
        )
        {
            Source = Source.Approve(reviewer);
            Destination = Destination.Approve(reviewer);
        }
    }

    internal void Return(string reason, ReportingActor reviewer)
    {
        Source = Source.Return(reason, reviewer);
        Destination = Destination.Return(reason, reviewer);
    }

    private static void EnsureBalanced(WorkEntryDetails source, WorkEntryDetails destination)
    {
        if (
            source.Hours >= 0
            || destination.Hours != -source.Hours
            || source.OriginalEntryId == null
            || source.OriginalEntryId != destination.OriginalEntryId
            || source.WorkDate != destination.WorkDate
            || source.CorrectionReason != destination.CorrectionReason
        )
            throw new InvalidOperationException(
                "A reallocation must balance on the original work date."
            );

        if (
            source.Attribution.ProjectId == destination.Attribution.ProjectId
            && source.Attribution.ArticleId == destination.Attribution.ArticleId
        )
            throw new TimeReportingValidationException(
                "time-reporting.reallocation.same-attribution"
            );
    }
}
