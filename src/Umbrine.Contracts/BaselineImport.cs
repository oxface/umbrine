using System.Text.Json.Serialization;

namespace Umbrine.Contracts;

/// <summary>Submitted versioned template contents for a validation preview.</summary>
public sealed record PreviewBaselineImport(string Csv);

/// <summary>The original contents and revision returned by a successful preview.</summary>
public sealed record ApplyBaselineImport(string Csv, string Revision);

[JsonConverter(typeof(JsonStringEnumConverter<BaselineImportAction>))]
public enum BaselineImportAction
{
    Create = 1,
    Update = 2,
    Unchanged = 3,
    Invalid = 4,
}

/// <summary>One logical CSV record, counting the header as record one.</summary>
public sealed record BaselineImportRow(
    int Record,
    string? SourceKey,
    string? Name,
    string? Detail,
    BaselineImportAction Action,
    string? Error = null
);

/// <summary>A revision is available only when every row can be applied.</summary>
public sealed record BaselineImportPreview(IReadOnlyList<BaselineImportRow> Rows, string? Revision);
