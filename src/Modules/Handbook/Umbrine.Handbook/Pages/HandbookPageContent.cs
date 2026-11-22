using Umbrine.Handbook.Contracts;

namespace Umbrine.Handbook.Pages;

internal sealed record HandbookPageContent
{
    internal const int TitleLimit = 200;
    internal const int SectionLimit = 100;
    internal const int MarkdownLimit = 250_000;

    private HandbookPageContent() { }

    public string Title { get; private init; } = "";
    public string Section { get; private init; } = "";
    public int Position { get; private init; }
    public string Markdown { get; private init; } = "";

    internal static HandbookPageContent Create(
        string title,
        string section,
        int position,
        string markdown
    )
    {
        var normalizedTitle = title.Trim();
        var normalizedSection = section.Trim();
        if (
            normalizedTitle.Length > TitleLimit
            || normalizedTitle.Contains('\0', StringComparison.Ordinal)
        )
            throw new HandbookValidationException("handbook.page.title-invalid");
        if (
            normalizedSection.Length > SectionLimit
            || normalizedSection.Contains('\0', StringComparison.Ordinal)
        )
            throw new HandbookValidationException("handbook.page.section-invalid");
        if (position < 0)
            throw new HandbookValidationException("handbook.page.position-invalid");
        if (markdown.Length > MarkdownLimit || markdown.Contains('\0', StringComparison.Ordinal))
            throw new HandbookValidationException("handbook.page.markdown-invalid");

        return new()
        {
            Title = normalizedTitle,
            Section = normalizedSection,
            Position = position,
            Markdown = markdown,
        };
    }

    internal void RequirePublicationContent()
    {
        if (Title.Length == 0 || Section.Length == 0 || string.IsNullOrWhiteSpace(Markdown))
            throw new HandbookValidationException("handbook.page.incomplete");
    }

    internal HandbookPageContent Snapshot() => this with { };
}
