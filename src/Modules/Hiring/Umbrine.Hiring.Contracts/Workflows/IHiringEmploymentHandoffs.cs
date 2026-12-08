using Umbrine.Contracts;

namespace Umbrine.Hiring.Contracts.Workflows;

public sealed record HireEmploymentIntakeItem(
    string ConsiderationSlug,
    string CandidateName,
    string OpeningName,
    DateOnly StartOn,
    bool EmploymentRecorded,
    bool SourceWithdrawn
);

public sealed record HireEmploymentHandoff(
    long Version,
    string CandidateName,
    string? ContactEmail,
    string OpeningSlug,
    DateOnly StartOn,
    Guid? EmploymentPeriodId,
    string? PersonSlug,
    bool SourceWithdrawn = false
)
{
    public string OpeningName { get; init; } = "";
    public bool SourceCorrectionPending { get; init; }
}

public sealed record ApplyHireEmploymentHandoff(long ExpectedVersion, string? ExistingPersonSlug);

/// <summary>Exposes the reviewed identity and start date of a confirmed hire to authorized Personnel staff.</summary>
/// <remarks>Application commands resolve the source from Hiring and use Personnel's idempotent employment operation.</remarks>
public interface IHiringEmploymentHandoffs
{
    /// <summary>Lists confirmed hire transfers in the admitted organization for Personnel intake.</summary>
    Task<PagedResult<HireEmploymentIntakeItem>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );

    Task<HireEmploymentHandoff?> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken
    );
    Task<HireEmploymentHandoff> ApplyAsync(
        string considerationSlug,
        ApplyHireEmploymentHandoff request,
        CancellationToken cancellationToken
    );
}
