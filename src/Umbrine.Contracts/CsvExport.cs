using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Umbrine.Contracts;

/// <summary>A finished CSV export and the name it is offered under.</summary>
public sealed record CsvFile(string Name, byte[] Content);

/// <summary>Writes a module's export dataset in the shared CSV format.</summary>
/// <remarks>
/// The owning module defines the columns, authorizes and limits the rows, and records the export.
/// An export is not an import template: <see cref="BaselineCsv"/> refuses its header.
/// </remarks>
public static partial class CsvExport
{
    /// <summary>The most rows one export may hold. A module refuses a larger dataset instead of cutting it.</summary>
    public const int MaxRows = 5_000;

    private const string LineEnd = "\r\n";

    private static readonly SearchValues<char> QuotedCharacters = SearchValues.Create(",\"\r\n");
    private static readonly UTF8Encoding Utf8WithByteOrderMark = new(
        encoderShouldEmitUTF8Identifier: true
    );

    /// <summary>Names a file by its dataset and UTC date, without a person or an organization.</summary>
    public static string FileName(string dataset, DateTimeOffset exportedAt) =>
        $"umbrine-{dataset}-{exportedAt.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.csv";

    /// <summary>Writes the header and every row as UTF-8 with a byte order mark.</summary>
    /// <remarks>
    /// Pass numbers, dates and identifiers as their own types. Only text can carry a formula, so only
    /// text gets an apostrophe where a spreadsheet could read a formula.
    /// </remarks>
    /// <exception cref="ArgumentException">A row does not match the header, or a value has no agreed format.</exception>
    public static byte[] Write(
        IReadOnlyList<string> header,
        IEnumerable<IReadOnlyList<object?>> rows
    )
    {
        var csv = new StringBuilder();
        AppendRow(csv, header);

        foreach (var row in rows)
        {
            if (row.Count != header.Count)
                throw new ArgumentException("Every row needs one value for each column.");

            AppendRow(csv, row);
        }

        return
        [
            .. Utf8WithByteOrderMark.GetPreamble(),
            .. Utf8WithByteOrderMark.GetBytes(csv.ToString()),
        ];
    }

    private static void AppendRow(StringBuilder csv, IReadOnlyList<object?> values) =>
        csv.AppendJoin(',', values.Select(value => Quote(Format(value)))).Append(LineEnd);

    private static string Format(object? value) =>
        value switch
        {
            null => "",
            string text => NeutralizeFormula(text),
            Guid id => id.ToString("D"),
            bool flag => flag ? "true" : "false",
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTimeOffset time => time.UtcDateTime.ToString(
                "yyyy-MM-dd'T'HH:mm:ss'Z'",
                CultureInfo.InvariantCulture
            ),
            int or long or decimal => ((IFormattable)value).ToString(
                null,
                CultureInfo.InvariantCulture
            ),
            _ => throw new ArgumentException(
                $"CSV exports have no format for {value.GetType().Name}."
            ),
        };

    private static string NeutralizeFormula(string text) => FormulaStart().Replace(text, "'");

    // The places that need an apostrophe: the start of a text, and after a separator inside it, because
    // a program may split the file at semicolons or tabs. Spaces can precede such a sign, and after a
    // separator quotes can too.
    [GeneratedRegex("""\A(?= *[=+\-@＝＋－＠]|[\t\r\n])|(?<=[;\t\r\n])(?=[" ]*[=+\-@＝＋－＠])""")]
    private static partial Regex FormulaStart();

    private static string Quote(string text) =>
        text.AsSpan().ContainsAny(QuotedCharacters)
            ? $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : text;
}
