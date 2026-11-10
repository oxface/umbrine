using System.Text.Json.Serialization;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.InterviewMethods;

namespace Umbrine.Hiring.Contracts.Interviews.Reports;

[JsonConverter(typeof(JsonStringEnumConverter<InterviewReportState>))]
public enum InterviewReportState
{
    Draft = 1,
    Completed = 2,
}

[JsonConverter(typeof(JsonStringEnumConverter<InterviewOverallRating>))]
public enum InterviewOverallRating
{
    StrongNo = 1,
    No = 2,
    Maybe = 3,
    Yes = 4,
    StrongYes = 5,
}

public sealed record InterviewReportFinding(
    string CriterionSlug,
    string? LevelKey,
    string Evidence,
    string Comment,
    IReadOnlyList<string> SourceKeys
)
{
    public string? RequirementGap { get; init; }

    private readonly List<string> sourceKeys = SourceKeys is null ? null! : SourceKeys.ToList();

    private InterviewReportFinding()
        : this("", null, "", "", []) { }

    public IReadOnlyList<string> SourceKeys
    {
        get => sourceKeys?.AsReadOnly()!;
        init => sourceKeys = value is null ? null! : value.ToList();
    }
}

public sealed record InterviewReportContent(
    string Summary,
    IReadOnlyList<InterviewReportFinding> Findings
)
{
    private readonly List<InterviewReportFinding> findings = Findings is null
        ? null!
        : Findings.ToList();

    private InterviewReportContent()
        : this("", []) { }

    public IReadOnlyList<InterviewReportFinding> Findings
    {
        get => findings?.AsReadOnly()!;
        init => findings = value is null ? null! : value.ToList();
    }
}

public sealed record InterviewReportSources(
    bool IncludeGeneralNotes,
    IReadOnlyList<Guid> EvidenceIds,
    string TranscriptText
);

/// <summary>Only explicitly selected, current-author evidence. A key identifies an input, not independent verification of its claims.</summary>
public sealed record InterviewReportSource(string Key, string Label, string Text);

public sealed record InterviewReportDetail(
    string InterviewSlug,
    long Version,
    InterviewReportContent Content,
    string ImpressionComment,
    InterviewReportSources Sources,
    string SourceVersion,
    bool IsSourceChanged,
    InterviewSessionDetail Interview,
    InterviewNotes Notes,
    InterviewMethodContext Methods,
    InterviewOverallRating? OverallRating,
    InterviewReportState State,
    int Revision,
    InterviewReportCompletionSummary? LatestCompletion
);

public sealed record SaveInterviewReport(
    long ExpectedVersion,
    string ExpectedSourceVersion,
    InterviewReportContent Content,
    string ImpressionComment,
    InterviewReportSources Sources,
    InterviewOverallRating? OverallRating = null
);

/// <summary>Private draft assessment for the current author of an explicitly accessible interview.</summary>
/// <remarks>There is no author selector or organizer override. Retained session rubrics are used, never the latest library revision.
/// Drafts allow incomplete judgments; a null level means unassessed and is distinct from a rubric's None level.
/// Business state, selected-source provenance and private audit commit atomically. This contract neither submits feedback nor changes progression.</remarks>
public interface IInterviewReports
{
    Task<InterviewReportDetail> GetAsync(string interviewSlug, CancellationToken cancellationToken);
    Task<InterviewReportDetail> SaveAsync(
        string interviewSlug,
        SaveInterviewReport request,
        CancellationToken cancellationToken
    );
    Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string interviewSlug,
        PageRequest page,
        CancellationToken cancellationToken
    );
}
