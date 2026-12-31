using System.Globalization;
using System.Text;
using Microsoft.VisualBasic.FileIO;
using Umbrine.Contracts;

namespace Umbrine.InferenceTests;

public sealed class CsvExportTests
{
    private static readonly string[] Header = ["id", "name", "note"];

    [Fact]
    public void CsvExport_PlainRows_WritesByteOrderMarkCommasAndWindowsLineEnds()
    {
        var content = CsvExport.Write(
            Header,
            [
                ["1", "Riley Chen", "ok"],
            ]
        );

        Assert.Equal([0xEF, 0xBB, 0xBF], content[..3]);
        Assert.Equal("id,name,note\r\n1,Riley Chen,ok\r\n", Encoding.UTF8.GetString(content[3..]));
    }

    [Fact]
    public void CsvExport_NoRows_WritesOnlyTheHeader()
    {
        Assert.Equal("id,name,note\r\n", Text(CsvExport.Write(Header, [])));
    }

    [Theory]
    [InlineData("Chen, Riley")]
    [InlineData("Riley \"Ry\" Chen")]
    [InlineData("\"")]
    [InlineData("first\r\nsecond")]
    [InlineData("first\nsecond")]
    [InlineData("Олена Коваль")]
    [InlineData("山田 太郎 🙂")]
    [InlineData(" padded ")]
    [InlineData("a=b+c-d@e")]
    [InlineData("")]
    public void CsvExport_Text_ReadsBackUnchanged(string text)
    {
        var rows = Read(
            CsvExport.Write(
                Header,
                [
                    ["1", text, "last"],
                    ["2", "next", null],
                ]
            )
        );

        Assert.Equal([Header, ["1", text, "last"], ["2", "next", ""]], rows);
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+1")]
    [InlineData("-1")]
    [InlineData("@SUM(A1)")]
    [InlineData("\tvalue")]
    [InlineData("\rvalue")]
    [InlineData("=HYPERLINK(\"https://example.test\",\"open\")")]
    public void CsvExport_FormulaLikeText_GetsALeadingApostrophe(string text)
    {
        var rows = Read(
            CsvExport.Write(
                Header,
                [
                    ["1", text, "last"],
                ]
            )
        );

        Assert.Equal(["1", "'" + text, "last"], rows[1]);
    }

    [Fact]
    public void CsvExport_TypedValues_UseStableFormatsInEveryCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");
        try
        {
            var id = Guid.Parse("0197a3f0-5b1c-7c2e-9d57-0f6d3c1b2a49");
            var time = new DateTimeOffset(2026, 12, 31, 1, 30, 5, TimeSpan.FromHours(2));
            string[] header = ["id", "date", "time", "hours", "change", "count", "flag", "empty"];
            var content = CsvExport.Write(
                header,
                [
                    [id, new DateOnly(2026, 2, 3), time, 1234.5m, -7.25m, -3, true, null],
                ]
            );

            Assert.Equal(
                "0197a3f0-5b1c-7c2e-9d57-0f6d3c1b2a49,2026-02-03,2026-12-30T23:30:05Z,1234.5,-7.25,-3,true,",
                Text(content).Split("\r\n")[1]
            );
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void CsvExport_RowThatDoesNotMatchTheHeader_IsRefused()
    {
        Assert.Throws<ArgumentException>(() =>
            CsvExport.Write(
                Header,
                [
                    ["1", "short"],
                ]
            )
        );
    }

    [Fact]
    public void CsvExport_ValueWithoutAnAgreedFormat_IsRefused()
    {
        Assert.Throws<ArgumentException>(() =>
            CsvExport.Write(
                Header,
                [
                    ["1", DayOfWeek.Monday, null],
                ]
            )
        );
    }

    [Fact]
    public void CsvExport_FileName_UsesTheDatasetAndUtcDate()
    {
        var localNewYear = new DateTimeOffset(2027, 1, 1, 1, 0, 0, TimeSpan.FromHours(2));

        Assert.Equal("umbrine-people-2026-12-31.csv", CsvExport.FileName("people", localNewYear));
    }

    private static string Text(byte[] content) => Encoding.UTF8.GetString(content[3..]);

    private static List<string[]> Read(byte[] content)
    {
        using var parser = new TextFieldParser(new MemoryStream(content), Encoding.UTF8);
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;

        var rows = new List<string[]>();
        while (parser.ReadFields() is { } fields)
            rows.Add(fields);

        return rows;
    }
}
