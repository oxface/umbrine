using Umbrine.Contracts;

namespace Umbrine.Hiring.Contracts.Authoring;

/// <summary>Formats caller-selected text after checking the owning record's maintenance boundary.</summary>
/// <remarks>Returns an editable proposal only. Apply is an ordinary owning-form edit/save; existing
/// version checks, business audit and dependent-source invalidation remain authoritative.</remarks>
public interface IHiringTextFormatting
{
    Task<FormattedText> FormatCandidateTextAsync(
        string candidateSlug,
        TextFormattingRequest request,
        CancellationToken cancellationToken
    );

    Task<FormattedText> FormatConsiderationTextAsync(
        string considerationSlug,
        TextFormattingRequest request,
        CancellationToken cancellationToken
    );

    Task<FormattedText> FormatOpeningTextAsync(
        string openingSlug,
        TextFormattingRequest request,
        CancellationToken cancellationToken
    );
}
