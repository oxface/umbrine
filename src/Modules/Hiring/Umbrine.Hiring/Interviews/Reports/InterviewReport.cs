using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;

namespace Umbrine.Hiring.Interviews.Reports;

internal sealed class InterviewReport
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid OwnerId { get; private set; }
    public long Version { get; private set; }
    public InterviewReportState State { get; private set; } = InterviewReportState.Draft;
    public int Revision { get; private set; } = 1;
    public string Summary { get; private set; } = "";
    public string ImpressionComment { get; private set; } = "";
    public InterviewOverallRating? OverallRating { get; private set; }
    public string SourceVersion { get; private set; } = "";
    public bool IncludeGeneralNotes { get; private set; } = true;
    public string TranscriptText { get; private set; } = "";
    private Guid[] evidenceIds = [];
    public IReadOnlyList<Guid> EvidenceIds => Array.AsReadOnly(evidenceIds);
    private List<ReportFinding> findings = [];
    public IReadOnlyList<ReportFinding> Findings => findings.AsReadOnly();

    internal static InterviewReport Create(Guid organizationId, Guid sessionId, Guid author) =>
        new()
        {
            OrganizationId = organizationId,
            SessionId = sessionId,
            OwnerId = author,
            Id = Guid.CreateVersion7(),
        };

    internal void UpdateDraft(
        SaveInterviewReport request,
        IReadOnlyList<InterviewCriterion> criteria,
        string sourceVersion
    )
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        EnsureDraft();
        InterviewReportRules.Validate(
            request.Content,
            request.ImpressionComment,
            request.Sources,
            criteria,
            request.OverallRating
        );

        Summary = request.Content.Summary;
        ImpressionComment = request.ImpressionComment;
        OverallRating = request.OverallRating;
        IncludeGeneralNotes = request.Sources.IncludeGeneralNotes;
        TranscriptText = request.Sources.TranscriptText;
        evidenceIds = request.Sources.EvidenceIds.ToArray();
        SourceVersion = sourceVersion;
        findings = request
            .Content.Findings.Select(
                (finding, position) => ReportFinding.Create(this, finding, position)
            )
            .ToList();
        Version++;
    }

    internal void EnsureDraft()
    {
        if (State != InterviewReportState.Draft)
            throw new HiringValidationException("hiring.report.completed");
    }

    internal void Complete(long expectedVersion, InterviewReportDetail reviewed)
    {
        if (Version != expectedVersion)
            throw new HiringConflictException();
        EnsureDraft();
        InterviewReportRules.ValidateCompletion(reviewed);
        State = InterviewReportState.Completed;
        SourceVersion = reviewed.SourceVersion;
        Version++;
    }

    internal void StartRevision(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new HiringConflictException();
        if (State != InterviewReportState.Completed)
            throw new HiringValidationException("hiring.report.not-completed");
        State = InterviewReportState.Draft;
        Revision++;
        Version++;
    }
}

internal sealed class ReportFinding
{
    public Guid OrganizationId { get; private set; }
    public Guid ReportId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public string? LevelKey { get; private set; }
    public string Evidence { get; private set; } = "";
    public string Comment { get; private set; } = "";
    public string? RequirementGap { get; private set; }
    public int Position { get; private set; }
    private string[] sourceKeys = [];
    public IReadOnlyList<string> SourceKeys => Array.AsReadOnly(sourceKeys);

    internal static ReportFinding Create(
        InterviewReport report,
        InterviewReportFinding finding,
        int position
    ) =>
        new()
        {
            OrganizationId = report.OrganizationId,
            ReportId = report.Id,
            CriterionSlug = finding.CriterionSlug,
            LevelKey = finding.LevelKey,
            Evidence = finding.Evidence,
            Comment = finding.Comment,
            RequirementGap = finding.RequirementGap,
            Position = position,
            sourceKeys = finding.SourceKeys.ToArray(),
        };
}
