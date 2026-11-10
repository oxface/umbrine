using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Considerations.Preparation.Authoring;

internal static class PreparationProposalRules
{
    internal static void Validate(
        InterviewPreparationProposal proposal,
        InterviewPreparationDraftInput input,
        IReadOnlyList<PreparationCatalogueItem> catalogue
    )
    {
        if (
            proposal is null
            || string.IsNullOrWhiteSpace(proposal.Summary)
            || proposal.Summary.Length > 16000
        )
            throw new HiringValidationException("hiring.preparation.invalid");
        InterviewPreparationRules.Validate(proposal.Sections);
        if (
            !proposal
                .Sections.Select(x => x.SectionKey)
                .SequenceEqual(input.Preparation.Blueprint.Content.Sections.Select(x => x.Key))
        )
            throw new HiringValidationException("hiring.preparation.invalid");
        var allowed = input
            .Preparation.Pool.Members.Where(x =>
                x.IsActive
                && (input.ParticipantIds.Count == 0 || input.ParticipantIds.Contains(x.PersonId))
            )
            .Select(x => x.PersonId)
            .ToHashSet();
        foreach (var section in proposal.Sections)
        {
            if (section.ParticipantIds.Any(id => !allowed.Contains(id)))
                throw new HiringValidationException("hiring.preparation.participant-unavailable");
            foreach (var material in section.Materials)
            {
                var source = catalogue.SingleOrDefault(x =>
                    x.Material.Slug == material.Slug && x.Material.Revision == material.Revision
                );
                if (
                    source is null
                    || !source.EligibleFor.Any(x =>
                        x.SectionKey == section.SectionKey
                        && x.PersonIds.Contains(material.PersonId)
                    )
                )
                    throw new HiringValidationException("hiring.preparation.material-unavailable");
                InterviewPreparationRules.ValidateUsage(material, source.Material);
            }
        }
    }

    internal static void ValidateParticipants(
        IReadOnlyList<Guid> participantIds,
        InterviewPreparationTarget target
    )
    {
        if (
            participantIds is null
            || participantIds.Count > 50
            || participantIds.Distinct().Count() != participantIds.Count
            || participantIds.Any(id =>
                !target.Pool.Members.Any(x => x.PersonId == id && x.IsActive)
            )
        )
            throw new HiringValidationException("hiring.preparation.participant-unavailable");
    }
}
