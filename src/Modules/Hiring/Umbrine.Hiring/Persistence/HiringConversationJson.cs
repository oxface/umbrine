using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;

namespace Umbrine.Hiring.Persistence;

/// <summary>Maps authoring values directly as tracked complex JSON, independently of opaque MAF state.</summary>
internal static class HiringConversationJson
{
    // EF 10 requires IList for complex collections, even with a mutable backing field.
    // Map the private list itself and preserve its public JSON name and read-only API.
    internal static void ConfigureContent(ComplexPropertyBuilder<CriterionDraft> content)
    {
        content.Ignore(x => x.Levels);
        content.ComplexCollection<List<RubricLevelDraft>, RubricLevelDraft>(
            "levels",
            levels => levels.HasJsonPropertyName(nameof(CriterionDraft.Levels))
        );
    }

    internal static void ConfigureProposal(ComplexPropertyBuilder<CriterionDraft> proposal)
    {
        proposal.ToJson("ProposalJson").IsRequired(false);
        ConfigureContent(proposal);
    }

    internal static void ConfigureProposal(ComplexPropertyBuilder<OpeningTypeProposal> proposal)
    {
        proposal.ToJson("ProposalJson").IsRequired(false);
        proposal.Ignore(x => x.Criteria);
        proposal.ComplexCollection<List<CriterionSuggestion>, CriterionSuggestion>(
            "criteria",
            criteria =>
            {
                criteria.HasJsonPropertyName(nameof(OpeningTypeProposal.Criteria));
                ConfigureSuggestions(criteria);
            }
        );
    }

    internal static void ConfigureProposal(ComplexPropertyBuilder<OpeningProposal> proposal)
    {
        proposal.ToJson("ProposalJson").IsRequired(false);
        proposal.Ignore(x => x.Requirements);
        proposal.ComplexCollection<List<OpeningRequirementDraft>, OpeningRequirementDraft>(
            "requirements",
            requirements =>
            {
                requirements.HasJsonPropertyName(nameof(OpeningProposal.Requirements));
                requirements.Property(x => x.Priority).HasConversion<string>();
            }
        );
        var scope = proposal.ComplexProperty(x => x.Scope);
        scope.IsRequired(false);
        scope.ComplexProperty(x => x.OpeningType).IsRequired(false);
        scope.Ignore(x => x.AdditionalCriteria);
        scope.ComplexCollection<
            List<OpeningAdditionalCriterionProposal>,
            OpeningAdditionalCriterionProposal
        >(
            "additionalCriteria",
            additional =>
            {
                additional.HasJsonPropertyName(nameof(OpeningScopeProposal.AdditionalCriteria));
                additional.Property(x => x.Priority).HasConversion<string>();
                ConfigureSuggestion(additional.ComplexProperty(x => x.Criterion));
            }
        );
    }

    internal static void ConfigureCatalogue(
        ComplexCollectionBuilder<CriterionCatalogueEntry> catalogue
    )
    {
        catalogue.ToJson("CatalogueJson");
        catalogue.ComplexProperty(
            x => x.Revision,
            revision => revision.ComplexProperty(x => x.Content, ConfigureContent)
        );
    }

    internal static void ConfigureTypeCatalogue(
        ComplexCollectionBuilder<OpeningTypeCatalogueEntry> catalogue
    )
    {
        catalogue.ToJson("TypeCatalogueJson");
        catalogue.ComplexProperty(
            x => x.Revision,
            revision =>
            {
                revision.ComplexProperty(
                    x => x.Content,
                    content =>
                    {
                        content.Ignore(x => x.Criteria);
                        content.ComplexCollection<
                            List<OpeningTypeCriterionReference>,
                            OpeningTypeCriterionReference
                        >(
                            "criteria",
                            criteria =>
                                criteria.HasJsonPropertyName(nameof(OpeningTypeDraft.Criteria))
                        );
                    }
                );
                revision.Ignore(x => x.Criteria);
                revision.ComplexCollection<List<OpeningTypeCriterion>, OpeningTypeCriterion>(
                    "criteria",
                    criteria =>
                    {
                        criteria.HasJsonPropertyName(nameof(OpeningTypeRevision.Criteria));
                        criteria.ComplexProperty(x => x.Content, ConfigureContent);
                    }
                );
            }
        );
    }

    private static void ConfigureSuggestions(
        ComplexCollectionBuilder<CriterionSuggestion> suggestions
    )
    {
        suggestions.Property(x => x.Action).HasConversion<string>();
        suggestions.Property(x => x.ChangeIntent).HasConversion<string>();
        suggestions.ComplexProperty(
            x => x.Content,
            content =>
            {
                content.IsRequired(false);
                ConfigureContent(content);
            }
        );
    }

    private static void ConfigureSuggestion(ComplexPropertyBuilder<CriterionSuggestion> suggestion)
    {
        suggestion.Property(x => x.Action).HasConversion<string>();
        suggestion.Property(x => x.ChangeIntent).HasConversion<string>();
        suggestion.ComplexProperty(
            x => x.Content,
            content =>
            {
                content.IsRequired(false);
                ConfigureContent(content);
            }
        );
    }
}
