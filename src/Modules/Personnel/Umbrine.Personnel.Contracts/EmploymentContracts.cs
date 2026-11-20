namespace Umbrine.Personnel.Contracts;

public sealed record ConfirmedHireSource(
    Guid SourceId,
    PersonProfile ReviewedProfile,
    DateOnly StartOn
);

public sealed record EmploymentPeriod(Guid Id, string PersonSlug, DateOnly StartOn);

/// <summary>Records an explicitly reviewed hire in the current organization.</summary>
/// <remarks>
/// Only a trusted application source supplies the confirmed-hire data. Personnel independently
/// checks people management authority and processes each source only once.
/// </remarks>
public interface IConfirmedHireEmployment
{
    Task<EmploymentPeriod?> FindAsync(Guid sourceId, CancellationToken cancellationToken);

    Task<EmploymentPeriod> RecordAsync(
        ConfirmedHireSource source,
        string? existingPersonSlug,
        CancellationToken cancellationToken
    );
}
