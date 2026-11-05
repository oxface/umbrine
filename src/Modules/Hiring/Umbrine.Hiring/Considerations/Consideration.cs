using System.Security.Cryptography;
using Umbrine.Hiring.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Considerations;

internal sealed class Consideration
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public Guid CandidateId { get; private set; }
    public Guid OpeningId { get; private set; }
    public Guid OwnerId { get; private set; }
    public long Version { get; private set; } = 1;
    public bool IsArchived { get; private set; }
    public string CvText { get; private set; } = "";
    public string ScreeningNotes { get; private set; } = "";
    public string BriefSummary { get; private set; } = "";
    public string BriefSourceVersion { get; private set; } = "";
    private List<CandidateBriefFindingRow> findings = [];
    public IReadOnlyList<CandidateBriefFindingRow> Findings => findings.AsReadOnly();

    internal static Consideration Create(
        Guid organizationId,
        Guid candidateId,
        Guid openingId,
        Guid ownerId,
        DateTimeOffset now
    ) =>
        new()
        {
            OrganizationId = organizationId,
            Id = Guid.CreateVersion7(now),
            Slug = "case-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
            CandidateId = candidateId,
            OpeningId = openingId,
            OwnerId = ownerId,
        };

    internal void SaveContext(SaveCandidateContext request)
    {
        EnsureEditable(request.ExpectedVersion);
        if (
            request.Context is null
            || request.Context.CvText is null
            || request.Context.CvText.Length > 250000
            || request.Context.ScreeningNotes is null
            || request.Context.ScreeningNotes.Length > 128000
        )
            throw new HiringValidationException("hiring.consideration.invalid");
        CvText = request.Context.CvText;
        ScreeningNotes = request.Context.ScreeningNotes;
        Version++;
    }

    internal void SaveBrief(
        CandidateBriefContent proposal,
        string sourceVersion,
        long expectedVersion
    )
    {
        EnsureEditable(expectedVersion);
        CandidateBriefRules.Validate(proposal);
        BriefSummary = proposal.Summary;
        BriefSourceVersion = sourceVersion;
        findings = proposal
            .Findings.Select((x, i) => CandidateBriefFindingRow.Create(OrganizationId, Id, x, i))
            .ToList();
        Version++;
    }

    internal void SetArchived(ArchiveHiringRecord request)
    {
        EnsureVersion(request.ExpectedVersion);
        IsArchived = request.IsArchived;
        Version++;
    }

    internal void EnsureEditable(long expectedVersion)
    {
        EnsureVersion(expectedVersion);
        if (IsArchived)
            throw new HiringConflictException();
    }

    internal void EnsureVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new HiringConflictException();
    }
}

internal sealed class CandidateBriefFindingRow
{
    public Guid OrganizationId { get; private set; }
    public Guid ConsiderationId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public string Evidence { get; private set; } = "";
    public string ToVerify { get; private set; } = "";
    public int Position { get; private set; }
    private string[] sourceKeys = [];
    public IReadOnlyList<string> SourceKeys => Array.AsReadOnly(sourceKeys);

    internal static CandidateBriefFindingRow Create(
        Guid organizationId,
        Guid considerationId,
        CandidateBriefFinding finding,
        int position
    ) =>
        new()
        {
            OrganizationId = organizationId,
            ConsiderationId = considerationId,
            CriterionSlug = finding.CriterionSlug,
            Evidence = finding.Evidence,
            ToVerify = finding.ToVerify,
            sourceKeys = finding.SourceKeys.ToArray(),
            Position = position,
        };
}
