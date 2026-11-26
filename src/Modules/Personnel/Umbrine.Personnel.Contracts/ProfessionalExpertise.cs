namespace Umbrine.Personnel.Contracts;

public sealed record ProfessionalExpertise(
    Guid PersonId,
    string SkillName,
    string? ConfirmedLevel,
    decimal? ConfirmedActiveMonths
);

/// <summary>Searches published skill names using approved professional outcomes in the current organization.</summary>
/// <remarks>Callers authorize discovery and supply eligible Personnel identities. Results contain no review
/// identifiers, source evidence, comments, or unconfirmed claims.</remarks>
public interface IProfessionalExpertiseDirectory
{
    Task<IReadOnlyList<ProfessionalExpertise>> SearchAsync(
        string term,
        IReadOnlyList<Guid> personIds,
        CancellationToken cancellationToken
    );
}
