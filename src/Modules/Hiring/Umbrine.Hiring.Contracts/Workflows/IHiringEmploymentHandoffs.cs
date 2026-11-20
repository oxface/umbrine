namespace Umbrine.Hiring.Contracts.Workflows;

public sealed record HireEmploymentHandoff(
    long Version,
    string CandidateName,
    string? ContactEmail,
    string OpeningSlug,
    DateOnly StartOn,
    Guid? EmploymentPeriodId,
    string? PersonSlug,
    bool SourceWithdrawn = false
);

public sealed record ApplyHireEmploymentHandoff(long ExpectedVersion, string? ExistingPersonSlug);

/// <summary>Exposes the reviewed identity and start date of a confirmed hire to authorized Personnel staff.</summary>
/// <remarks>Application commands resolve the source from Hiring and use Personnel's idempotent employment operation.</remarks>
public interface IHiringEmploymentHandoffs
{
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
