namespace Umbrine.Contracts;

/// <summary>Selected text and optional instructions for a formatting-only proposal.</summary>
/// <remarks>Refinement supplies the original text again together with the previous proposal.
/// Neither generation nor refinement writes the owning business record.</remarks>
public sealed record TextFormattingRequest(
    string SourceText,
    string Instruction = "",
    string? PreviousMarkdown = null
);

/// <summary>Editable Markdown proposed for explicit adoption by the owning form.</summary>
public sealed record FormattedText(string Markdown);
