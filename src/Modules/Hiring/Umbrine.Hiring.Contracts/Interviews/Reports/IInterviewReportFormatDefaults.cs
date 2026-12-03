namespace Umbrine.Hiring.Contracts.Interviews.Reports;

public static class InterviewReportFormatPermissions
{
    public const string Configure = "hiring.interview-report-format.configure";
}

public sealed record InterviewReportFormatDefaults(
    long Version,
    string? OverallSummary,
    string? CriterionFinding
);

public sealed record SaveInterviewReportFormatDefaults(
    long ExpectedVersion,
    string? OverallSummary = null,
    string? CriterionFinding = null
);

/// <summary>Organization defaults for the prose layout of individual interview assessment drafts.</summary>
/// <remarks>Both operations require the selected organization's explicit format configuration grant.</remarks>
public interface IInterviewReportFormatDefaults
{
    /// <summary>Reads the selected organization's defaults, returning version zero when none have been saved.</summary>
    Task<InterviewReportFormatDefaults> GetAsync(CancellationToken cancellationToken);

    /// <summary>Replaces both defaults; omitted and blank values clear their target.</summary>
    /// <remarks>Owns its transaction and commits the versioned write and accepted-change audit together.
    /// A stale version or competing write conflicts; nonblank values exceeding 16,000 characters or
    /// containing a null character fail validation. No rejected write records an accepted change.
    /// Assessments, sources and pending proposals are not changed.</remarks>
    Task<InterviewReportFormatDefaults> SaveAsync(
        SaveInterviewReportFormatDefaults request,
        CancellationToken cancellationToken
    );
}
