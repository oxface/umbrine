using System.Security.Cryptography;
using System.Text.Json;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Considerations.Briefs.Authoring;

/// <summary>Request-scoped authorized target and adoption seam. The caller owns transaction, source locks and durable conversation commit.</summary>
internal interface ICandidateBriefAuthoring
{
    Task<CandidateBriefTarget> GetTargetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    );

    /// <summary>Flushes business state and audit inside the caller's transaction; does not commit it.</summary>
    Task<CandidateBriefDetail> ApplyProposalAsync(
        CandidateBriefTarget target,
        CandidateBriefContent proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    );
}

internal sealed record CandidateBriefTarget(
    Consideration Consideration,
    CandidateDetail Candidate,
    OpeningDetail Opening
)
{
    internal Guid ConsiderationId => Consideration.Id;
    internal long Version => Consideration.Version;
    internal CandidateContext Sources =>
        new(Consideration.CvText, Consideration.ScreeningNotes)
        {
            BackgroundNotes = Consideration.BackgroundNotes,
        };
    internal CandidateBriefContent Content => Consideration.ToBrief();
    internal string SourceVersion =>
        Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        Candidate = new { Candidate.Slug, Candidate.Profile.Name },
                        Opening,
                        Sources,
                    }
                )
            )
        );
}
