using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Hiring.Interviews.Reports;

internal sealed class InterviewReportFormatDefaultsRow
{
    internal const int MaximumLength = 16000;
    public Guid OrganizationId { get; private set; }
    public long Version { get; private set; }
    public string? OverallSummary { get; private set; }
    public string? CriterionFinding { get; private set; }

    internal static InterviewReportFormatDefaultsRow Create(Guid organizationId) =>
        new() { OrganizationId = organizationId };

    internal void Change(SaveInterviewReportFormatDefaults request)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        var summary = Normalize(request.OverallSummary);
        var finding = Normalize(request.CriterionFinding);

        OverallSummary = summary;
        CriterionFinding = finding;
        Version++;
    }

    private static string? Normalize(string? format)
    {
        if (string.IsNullOrWhiteSpace(format))
            return null;
        if (format.Length > MaximumLength || format.Contains('\0'))
            throw new HiringValidationException("hiring.report-format.invalid");
        return format;
    }
}
