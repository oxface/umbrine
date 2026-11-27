using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;

namespace Umbrine.Contracts;

/// <summary>Reads bounded, fixed-header CSV templates. Modules own field and reference validation.</summary>
public static class BaselineCsv
{
    public const int MaxCharacters = 128 * 1024;
    public const int MaxRows = 250;

    public sealed record Row(int Record, string[] Fields)
    {
        public string SourceKey => Fields[0];
    }

    public sealed record Input(IReadOnlyList<Row> Rows, IReadOnlyList<BaselineImportRow> Errors);

    public static Input Read(string csv, params string[] header)
    {
        if (string.IsNullOrEmpty(csv))
            return new([], [Invalid(1, "import.header-invalid")]);

        if (csv.Length > MaxCharacters)
            return new([], [Invalid(1, "import.file-too-large")]);

        if (csv.Contains('\0'))
            return new([], [Invalid(1, "import.malformed-csv")]);

        using var parser = new TextFieldParser(new StringReader(csv.TrimStart('\uFEFF')));
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;
        var rows = new List<Row>();
        var errors = new List<BaselineImportRow>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var record = 1;
        try
        {
            if (parser.ReadFields() is not { } actual || !actual.SequenceEqual(header))
                return new([], [Invalid(record, "import.header-invalid")]);

            while (!parser.EndOfData)
            {
                record++;
                if (record > MaxRows + 1)
                    return new([], [Invalid(record, "import.too-many-rows")]);

                var fields = parser.ReadFields()!;
                if (fields.Length != header.Length)
                {
                    errors.Add(Invalid(record, "import.column-count"));
                    continue;
                }

                fields[0] = fields[0].Trim();
                var sourceKey = fields[0];
                if (!IsSourceKey(sourceKey))
                {
                    errors.Add(Invalid(record, "import.source-key-invalid"));
                    continue;
                }

                if (!keys.Add(sourceKey))
                {
                    errors.Add(Invalid(record, "import.source-key-duplicate", sourceKey));
                    continue;
                }

                rows.Add(new(record, fields));
            }
        }
        catch (MalformedLineException)
        {
            errors.Add(Invalid(record, "import.malformed-csv"));
        }

        if (record == 1)
            errors.Add(Invalid(record, "import.no-rows"));

        return new(rows, errors);
    }

    public static bool IsSourceKey(string key) =>
        key.Length is > 0 and <= 80
        && key.All(character =>
            char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.'
        );

    public static BaselineImportRow Invalid(int record, string error, string? sourceKey = null) =>
        new(record, sourceKey, null, null, BaselineImportAction.Invalid, error);

    /// <summary>Combines original input and module-selected concurrency state for preview confirmation.</summary>
    public static BaselineImportPreview Preview<T>(
        string csv,
        IEnumerable<BaselineImportRow> rows,
        T state
    )
    {
        var ordered = rows.OrderBy(item => item.Record).ToArray();
        var revision = ordered.Any(item => item.Action == BaselineImportAction.Invalid)
            ? null
            : Convert.ToHexStringLower(
                SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { csv, state }))
            );
        return new(ordered, revision);
    }
}
