namespace Umbrine.TimeReporting.Contracts;

/// <summary>Reads a person's reporting-month openness within the current organization.</summary>
/// <remarks>The consuming operation enforces actor linkage, authority and date bounds. This contract
/// is for trusted module operations and is not exposed directly over HTTP.</remarks>
public interface IOpenReportingMonths
{
    /// <summary>
    /// Returns whether the month containing <paramref name="workDate"/> has no closure for the person.
    /// This read does not lock the month or reserve it for a subsequent write.
    /// </summary>
    Task<bool> IsMonthOpenAsync(
        Guid personId,
        DateOnly workDate,
        CancellationToken cancellationToken
    );
}
