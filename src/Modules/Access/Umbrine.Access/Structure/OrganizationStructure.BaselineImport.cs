using Umbrine.Access.Contracts;
using Umbrine.Contracts;

namespace Umbrine.Access.Structure;

internal sealed partial class OrganizationStructure
{
    /// <summary>Stages validated rows on the local aggregate. The caller discards any plan with errors.</summary>
    internal (
        BaselineImportPreview Preview,
        IReadOnlyList<OrganizationStructureImportedV1> Changes
    ) PrepareBaselineImport(string csv)
    {
        var input = BaselineCsv.Read(
            csv,
            "structure_source_key_v1",
            "kind",
            "name",
            "parent_source_key"
        );
        var initialVersion = Version;
        var imported = definitions
            .Where(item => item.ImportSourceKey is not null)
            .ToDictionary(item => item.ImportSourceKey!, StringComparer.Ordinal);
        var results = input.Errors.ToList();
        var changes = new List<OrganizationStructureImportedV1>();
        foreach (var row in input.Rows)
        {
            var name = row.Fields[2].Trim();
            var parentKey = row.Fields[3].Trim();
            try
            {
                var kind = ParseImportedKind(row.Fields[1].Trim());
                var parentId = ResolveImportedParent(imported, kind, parentKey);
                var existing = imported.GetValueOrDefault(row.SourceKey);
                var change = UpsertImportedDefinition(
                    row.SourceKey,
                    kind,
                    name,
                    parentId,
                    existing
                );
                var action = BaselineImportAction.Unchanged;
                if (change is not null)
                {
                    changes.Add(new(change.Version, row.SourceKey, change.Before, change.After));
                    action = change.Before is null
                        ? BaselineImportAction.Create
                        : BaselineImportAction.Update;
                    if (action == BaselineImportAction.Create)
                        imported.Add(row.SourceKey, definitions[^1]);
                }

                results.Add(
                    new(
                        row.Record,
                        row.SourceKey,
                        name,
                        string.IsNullOrEmpty(parentKey) ? kind.ToString() : $"{kind} / {parentKey}",
                        action
                    )
                );
            }
            catch (AccessValidationException error)
            {
                results.Add(BaselineCsv.Invalid(row.Record, error.Code, row.SourceKey));
            }
        }

        return (BaselineCsv.Preview(csv, results, new { OrganizationId, initialVersion }), changes);
    }

    private OrganizationStructureChangedV1? UpsertImportedDefinition(
        string sourceKey,
        StructureDefinitionKind kind,
        string name,
        Guid? parentId,
        OrganizationStructureDefinition? existing
    )
    {
        if (existing is null)
            return CreateDefinition(new(kind, name, parentId, Version), sourceKey);

        if (existing.ArchivedAt is not null)
            throw new AccessValidationException("import.structure-archived");
        if (existing.Kind != kind)
            throw new AccessValidationException("import.structure-kind-changed");

        return Revise(existing.Id, new(name, parentId, Version));
    }

    private static StructureDefinitionKind ParseImportedKind(string kind) =>
        kind switch
        {
            "BusinessUnit" => StructureDefinitionKind.BusinessUnit,
            "Department" => StructureDefinitionKind.Department,
            "Location" => StructureDefinitionKind.Location,
            _ => throw new AccessValidationException("organization.structure.kind-invalid"),
        };

    private static Guid? ResolveImportedParent(
        Dictionary<string, OrganizationStructureDefinition> imported,
        StructureDefinitionKind kind,
        string parentKey
    )
    {
        if (parentKey.Length == 0)
            return null;

        if (kind == StructureDefinitionKind.Location)
            throw new AccessValidationException("organization.structure.parent-invalid");

        if (
            !imported.TryGetValue(parentKey, out var parent)
            || parent.ArchivedAt is not null
            || parent.Kind == StructureDefinitionKind.Location
        )
            throw new AccessValidationException("import.structure-parent-missing");

        return parent.Id;
    }
}
