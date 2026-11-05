using System.Text.Json.Serialization;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Contracts.Considerations.Briefs;

public sealed record CandidateBriefFinding(
    string CriterionSlug,
    string Evidence,
    string ToVerify,
    IReadOnlyList<string> SourceKeys
)
{
    private readonly List<string> sourceKeys = SourceKeys is null ? null! : SourceKeys.ToList();
    private readonly List<CandidateBriefWarning> warnings = [];

    private CandidateBriefFinding()
        : this("", "", "", []) { }

    public IReadOnlyList<string> SourceKeys
    {
        get => sourceKeys?.AsReadOnly()!;
        init => sourceKeys = value is null ? null! : value.ToList();
    }

    [JsonRequired]
    public IReadOnlyList<CandidateBriefWarning> Warnings
    {
        get => warnings?.AsReadOnly()!;
        init => warnings = value is null ? null! : value.ToList();
    }
}

public sealed record CandidateBriefContent(
    string Summary,
    IReadOnlyList<CandidateBriefFinding> Findings
)
{
    private readonly List<CandidateBriefFinding> findings = Findings is null
        ? null!
        : Findings.ToList();

    private CandidateBriefContent()
        : this("", []) { }

    public IReadOnlyList<CandidateBriefFinding> Findings
    {
        get => findings?.AsReadOnly()!;
        init => findings = value is null ? null! : value.ToList();
    }
}

public sealed record CandidateBriefDetail(
    string ConsiderationSlug,
    long Version,
    CandidateBriefContent Content,
    string SourceVersion,
    bool IsSourceChanged,
    bool IsArchived,
    CandidateDetail Candidate,
    CandidateContext Context,
    OpeningDetail Opening
);

public sealed record SaveCandidateBrief(
    CandidateBriefContent Content,
    long ExpectedVersion,
    string ExpectedSourceVersion
);

/// <summary>Owns the editable candidate preparation brief; evidence gaps are not proficiency findings or hiring recommendations.</summary>
/// <remarks>Uses consideration access, current permitted candidate context and Opening requirements. Manual save and proposal adoption preserve source versions and attributable history. The caller reviews all generated content.</remarks>
public interface ICandidateBriefService
{
    Task<CandidateBriefDetail> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    );
    Task<CandidateBriefDetail> SaveAsync(
        string considerationSlug,
        SaveCandidateBrief request,
        CancellationToken cancellationToken
    );
}
