namespace Umbrine.Personnel.Contracts;

public sealed record PersonnelEmploymentDates(Guid PersonId, DateOnly StartOn, DateOnly? EndOn);

/// <summary>Provides recorded employment dates for an admitted business module.</summary>
public interface IPersonnelEmploymentDates
{
    /// <summary>Lists the inclusive employment periods for the requested people in the current tenant.</summary>
    Task<IReadOnlyList<PersonnelEmploymentDates>> ListAsync(
        Guid[] personIds,
        CancellationToken cancellationToken
    );
}
