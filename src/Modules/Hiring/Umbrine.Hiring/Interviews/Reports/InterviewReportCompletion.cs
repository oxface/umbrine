using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Hiring.Interviews.Reports;

/// <summary>Append-only business snapshot, distinct from mutable drafting state and audit events.</summary>
internal sealed class InterviewReportCompletion
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid ReportId { get; private set; }
    public int Revision { get; private set; }
    public DateTimeOffset CompletedAt { get; private set; }
    public InterviewOverallRating OverallRating { get; private set; }
    public string Summary { get; private set; } = "";
    public string ImpressionComment { get; private set; } = "";
    public string SourceVersion { get; private set; } = "";
    public string OrganizationMethod { get; private set; } = "";
    public string PersonalMethod { get; private set; } = "";
    private List<CompletedReportFinding> findings = [];
    public IReadOnlyList<CompletedReportFinding> Findings => findings.AsReadOnly();
    private List<CompletedReportSource> sources = [];
    public IReadOnlyList<CompletedReportSource> Sources => sources.AsReadOnly();

    internal static InterviewReportCompletion Capture(
        InterviewReport report,
        InterviewReportDetail draft,
        IReadOnlyList<InterviewReportSource> selectedSources,
        DateTimeOffset completedAt
    )
    {
        var completion = new InterviewReportCompletion
        {
            OrganizationId = report.OrganizationId,
            Id = Guid.CreateVersion7(completedAt),
            ReportId = report.Id,
            Revision = report.Revision,
            CompletedAt = completedAt,
            OverallRating = draft.OverallRating!.Value,
            Summary = draft.Content.Summary,
            ImpressionComment = draft.ImpressionComment,
            SourceVersion = draft.SourceVersion,
            OrganizationMethod = draft.Methods.OrganizationInstructions,
            PersonalMethod = draft.Methods.PersonalInstructions,
        };
        completion.findings = draft
            .Content.Findings.Select(
                (finding, position) => CompletedReportFinding.Create(completion, finding, position)
            )
            .ToList();
        completion.sources = selectedSources
            .Select(
                (source, position) => CompletedReportSource.Create(completion, source, position)
            )
            .ToList();
        return completion;
    }
}

internal sealed class CompletedReportFinding
{
    public Guid OrganizationId { get; private set; }
    public Guid CompletionId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public string? LevelKey { get; private set; }
    public string Evidence { get; private set; } = "";
    public string Comment { get; private set; } = "";
    public string? RequirementGap { get; private set; }
    public int Position { get; private set; }
    private string[] sourceKeys = [];
    public IReadOnlyList<string> SourceKeys => Array.AsReadOnly(sourceKeys);

    internal static CompletedReportFinding Create(
        InterviewReportCompletion completion,
        InterviewReportFinding finding,
        int position
    ) =>
        new()
        {
            OrganizationId = completion.OrganizationId,
            CompletionId = completion.Id,
            CriterionSlug = finding.CriterionSlug,
            LevelKey = finding.LevelKey,
            Evidence = finding.Evidence,
            Comment = finding.Comment,
            RequirementGap = finding.RequirementGap,
            Position = position,
            sourceKeys = finding.SourceKeys.ToArray(),
        };
}

internal sealed class CompletedReportSource
{
    public Guid OrganizationId { get; private set; }
    public Guid CompletionId { get; private set; }
    public string Key { get; private set; } = "";
    public string Label { get; private set; } = "";
    public string Text { get; private set; } = "";
    public int Position { get; private set; }

    internal static CompletedReportSource Create(
        InterviewReportCompletion completion,
        InterviewReportSource source,
        int position
    ) =>
        new()
        {
            OrganizationId = completion.OrganizationId,
            CompletionId = completion.Id,
            Key = source.Key,
            Label = source.Label,
            Text = source.Text,
            Position = position,
        };
}
