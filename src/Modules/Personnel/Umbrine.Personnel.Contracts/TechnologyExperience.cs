using System.Text.RegularExpressions;

namespace Umbrine.Personnel.Contracts;

public sealed record TechnologyExperience(
    Guid Id,
    string[] Technologies,
    string? DeploymentContext,
    string? Provider,
    string Activity,
    DateOnly LastUsedOn,
    long Version
);

public sealed record SaveTechnologyExperience(
    string[] Technologies,
    string? DeploymentContext,
    string? Provider,
    string Activity,
    DateOnly LastUsedOn,
    long? ExpectedVersion
);

public sealed record PersonTechnologyExperience(Guid PersonId, TechnologyExperience Experience);

/// <summary>Manages discoverable technology experience on the caller's linked Personnel profile.</summary>
public interface IMyTechnologyExperience
{
    /// <summary>Lists the active entries on the caller's linked profile.</summary>
    Task<IReadOnlyList<TechnologyExperience>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Records an employee's own technology experience.</summary>
    Task<TechnologyExperience> CreateAsync(
        SaveTechnologyExperience request,
        CancellationToken cancellationToken
    );

    /// <summary>Updates an owned entry against its expected version.</summary>
    Task<TechnologyExperience> UpdateAsync(
        Guid id,
        SaveTechnologyExperience request,
        CancellationToken cancellationToken
    );

    /// <summary>Removes an owned entry from discovery against its expected version.</summary>
    Task RemoveAsync(Guid id, long expectedVersion, CancellationToken cancellationToken);
}

/// <summary>Reads discoverable experience for people already admitted by the consuming workflow.</summary>
public interface ITechnologyExperienceDirectory
{
    /// <summary>Finds active tenant-scoped experience matching any of the specified technology keys.</summary>
    Task<IReadOnlyList<PersonTechnologyExperience>> FindAsync(
        Guid[] personIds,
        string[] technologyKeys,
        CancellationToken cancellationToken
    );

    /// <summary>Lists technology labels on active experience for the admitted people.</summary>
    Task<IReadOnlyList<string>> ListLabelsAsync(
        Guid[] personIds,
        CancellationToken cancellationToken
    );
}

/// <summary>Canonicalizes technology vocabulary shared by profile entries and project requests.</summary>
public static partial class TechnologyTerms
{
    public const int MaxTerms = 8;
    public const int MaxTermLength = 80;

    public static string Key(string value)
    {
        var key = Separators().Replace(value.Trim(), " ").Trim().ToLowerInvariant();
        return key == "k8s" ? "kubernetes" : key;
    }

    public static string Display(string value) =>
        Key(value) == "kubernetes" ? "Kubernetes" : value.Trim();

    public static string[] DistinctLabels(string[] terms) =>
        terms.Select(Display).DistinctBy(Key).ToArray();

    public static bool AreValid(string[]? terms) =>
        terms is { Length: <= MaxTerms }
        && terms.All(term =>
            term is not null
            && term.Trim().Length is >= 2 and <= MaxTermLength
            && Key(term).Length > 0
        );

    [GeneratedRegex(@"[\s-]+")]
    private static partial Regex Separators();
}
