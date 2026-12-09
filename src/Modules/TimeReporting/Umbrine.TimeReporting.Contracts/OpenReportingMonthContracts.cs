namespace Umbrine.TimeReporting.Contracts;

/// <summary>Tells other modules which of a person's reporting months can still accept work.</summary>
/// <remarks>The consuming operation enforces actor linkage and authority. This contract is for trusted
/// module operations and is not exposed directly over HTTP.</remarks>
public interface IOpenReportingMonths
{
    /// <summary>
    /// Returns the first day of the earliest month, starting at the month containing
    /// <paramref name="notBefore"/>, that the person's reporting has not closed. Months close
    /// independently, so a later closed month does not move the result, and a person with no
    /// closure in that range gets the month containing <paramref name="notBefore"/>.
    /// </summary>
    Task<DateOnly> FindEarliestOpenMonthAsync(
        Guid personId,
        DateOnly notBefore,
        CancellationToken cancellationToken
    );
}
