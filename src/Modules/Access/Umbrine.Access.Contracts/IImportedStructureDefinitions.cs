namespace Umbrine.Access.Contracts;

public sealed record ImportedStructureDefinition(string SourceKey, StructureDefinition Definition);

/// <summary>Resolves source keys within the admitted organization's structure.</summary>
public interface IImportedStructureDefinitions
{
    /// <summary>Returns matched definitions, including archived ones for reference validation.</summary>
    Task<IReadOnlyList<ImportedStructureDefinition>> ResolveAsync(
        string[] sourceKeys,
        CancellationToken cancellationToken
    );
}
