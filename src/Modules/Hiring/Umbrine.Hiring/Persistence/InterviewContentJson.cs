using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.Persistence;

internal static class InterviewContentJson
{
    internal static void ConfigureDraft(ComplexPropertyBuilder<InterviewContentDraft> draft)
    {
        draft.Property(value => value.Kind).HasConversion<string>();
        draft.ComplexProperty(value => value.Text, ConfigureText);
        draft.Ignore(value => value.Criteria);
        draft.ComplexCollection<List<InterviewCriterionReference>, InterviewCriterionReference>(
            "criteria",
            ConfigureReferences
        );
    }

    internal static void ConfigureProposal(
        ComplexPropertyBuilder<InterviewContentProposal> proposal
    )
    {
        proposal.ComplexProperty(value => value.Text, ConfigureText);
        proposal.Ignore(value => value.Criteria);
        proposal.ComplexCollection<List<InterviewCriterionReference>, InterviewCriterionReference>(
            "criteria",
            ConfigureReferences
        );
    }

    internal static void ConfigureText(ComplexPropertyBuilder<InterviewContentText> text)
    {
        text.Property(value => value.TechnologyContext).IsRequired(false);
    }

    internal static void ConfigureReferences(
        ComplexCollectionBuilder<InterviewCriterionReference> references
    )
    {
        references.HasJsonPropertyName(nameof(InterviewContentDraft.Criteria));
        references.Ignore(value => value.LevelGuidance);
        references.ComplexCollection<List<InterviewLevelGuidance>, InterviewLevelGuidance>(
            "levelGuidance",
            guidance =>
                guidance.HasJsonPropertyName(nameof(InterviewCriterionReference.LevelGuidance))
        );
    }
}
