using System.Security.Cryptography;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Candidates;

internal sealed class Candidate
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public string Name { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string ExternalReference { get; private set; } = "";
    public bool IsArchived { get; private set; }

    internal static Candidate Create(Guid organizationId, DateTimeOffset now) =>
        new()
        {
            OrganizationId = organizationId,
            Id = Guid.CreateVersion7(now),
            Slug = "candidate-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
        };

    internal void Save(SaveCandidate request)
    {
        EnsureVersion(request.ExpectedVersion);
        Validate(request.Profile);
        if (IsArchived)
            throw new HiringConflictException();
        Name = request.Profile.Name;
        Email = request.Profile.Email;
        ExternalReference = request.Profile.ExternalReference;
        Version++;
    }

    internal void SetArchived(ArchiveHiringRecord request)
    {
        EnsureVersion(request.ExpectedVersion);
        IsArchived = request.IsArchived;
        Version++;
    }

    internal void EnsureVersion(long expected)
    {
        if (Version != expected)
            throw new HiringConflictException();
    }

    internal static void Validate(CandidateProfile profile)
    {
        if (
            profile is null
            || profile.Name is null
            || profile.Name.Length > 200
            || profile.Email is null
            || profile.Email.Length > 320
            || profile.ExternalReference is null
            || profile.ExternalReference.Length > 2000
        )
            throw new HiringValidationException("hiring.candidate.invalid");
    }
}
