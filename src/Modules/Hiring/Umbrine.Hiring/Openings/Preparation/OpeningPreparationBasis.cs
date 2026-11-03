using System.Security.Cryptography;
using System.Text.Json;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.Hiring.Openings.Preparation;

/// <summary>Canonical assessment inputs: cosmetic Opening names and coordinator changes do not invalidate review.</summary>
internal static class OpeningPreparationBasis
{
    internal static string Fingerprint(OpeningDetail opening, Guid? reviewerPersonId) =>
        Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        ReviewerPersonId = reviewerPersonId,
                        opening.Draft.Description,
                        opening.Draft.BackgroundNotes,
                        opening.Draft.OpeningType,
                        Criteria = opening
                            .Source.Criteria.OrderBy(x => x.CriterionSlug, StringComparer.Ordinal)
                            .Select(criterion => new
                            {
                                criterion.CriterionSlug,
                                criterion.Revision,
                                criterion.Content,
                                Requirement = opening.Draft.Requirements.SingleOrDefault(x =>
                                    x.CriterionSlug == criterion.CriterionSlug
                                )
                                    ?? new OpeningRequirementDraft(
                                        criterion.CriterionSlug,
                                        null,
                                        null,
                                        "",
                                        false
                                    ),
                            }),
                    }
                )
            )
        );
}
