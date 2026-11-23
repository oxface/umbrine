namespace Umbrine.TimeReporting;

internal sealed record PriorPeriodAdjustmentReference
{
    internal PriorPeriodAdjustmentReference(
        Guid originalEntryId,
        DateOnly actualWorkDate,
        ReportingMonth adjustmentMonth
    )
    {
        ArgumentOutOfRangeException.ThrowIfEqual(originalEntryId, Guid.Empty);
        var originalMonth = ReportingMonth.Containing(actualWorkDate);
        if (originalMonth.FirstDate >= adjustmentMonth.FirstDate)
            throw new ArgumentException(
                "The adjustment month must follow the actual work date.",
                nameof(adjustmentMonth)
            );

        OriginalEntryId = originalEntryId;
        ActualWorkDate = actualWorkDate;
        OriginalMonth = originalMonth;
        AdjustmentMonth = adjustmentMonth;
    }

    public Guid OriginalEntryId { get; }
    public DateOnly ActualWorkDate { get; }
    public ReportingMonth OriginalMonth { get; }
    public ReportingMonth AdjustmentMonth { get; }
}
