using System.Globalization;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Imports;

internal sealed record DatedRelationshipImportRow(
    int Record,
    string SourceKey,
    string PersonKey,
    string TargetKey,
    DateOnly StartsOn,
    DateOnly? EndsOn
)
{
    internal BaselineImportRow Error(string code) => BaselineCsv.Invalid(Record, code, SourceKey);

    internal BaselineImportRow Result(string person, string target, BaselineImportAction action) =>
        new(
            Record,
            SourceKey,
            person,
            $"{target} · {StartsOn:yyyy-MM-dd} – {EndsOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "…"}",
            action
        );

    internal static (DatedRelationshipImportRow[] Rows, List<BaselineImportRow> Errors) Read(
        string csv,
        string versionedKeyHeader,
        string targetHeader
    )
    {
        var input = BaselineCsv.Read(
            csv,
            versionedKeyHeader,
            "person_source_key",
            targetHeader,
            "starts_on",
            "ends_on"
        );
        var rows = new List<DatedRelationshipImportRow>();
        var errors = input.Errors.ToList();
        foreach (var row in input.Rows)
        {
            try
            {
                rows.Add(
                    new(
                        row.Record,
                        row.SourceKey,
                        row.Fields[1].Trim(),
                        row.Fields[2].Trim(),
                        ReadDate(row.Fields[3].Trim()),
                        row.Fields[4].Trim() is { Length: > 0 } end ? ReadDate(end) : null
                    )
                );
            }
            catch (PersonnelValidationException error)
            {
                errors.Add(BaselineCsv.Invalid(row.Record, error.Code, row.SourceKey));
            }
        }

        return (rows.ToArray(), errors);
    }

    private static DateOnly ReadDate(string value) =>
        DateOnly.TryParseExact(
            value,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date
        )
        && date != default
            ? date
            : throw new PersonnelValidationException("import.relationship-date-format");
}
