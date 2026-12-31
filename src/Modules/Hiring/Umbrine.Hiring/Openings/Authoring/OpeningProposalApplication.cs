using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Openings.Authoring;

/// <summary>Adopts Opening scope and criterion drafts in the caller's business/native-store transaction.</summary>
internal sealed class OpeningProposalApplication(
    IOpeningAuthoring authoring,
    OpeningSources sources,
    HiringDefinitionLocks definitionLocks,
    CriterionSuggestionApplication criteria
)
{
    /// <remarks><paramref name="reviewed"/> is the source snapshot shown with the proposal. Apply resolves the effective
    /// rubric again under source locks and refuses a different one, so no target adopts a meaning that was not
    /// reviewed. Throws <see cref="HiringConflictException"/> before any change when the proposal needs a new review.</remarks>
    internal async Task<OpeningProposalApplicationResult> ApplyAsync(
        OpeningAuthoringTarget target,
        OpeningConversationRow conversation,
        OpeningSource reviewed,
        CancellationToken cancellationToken
    )
    {
        var proposal = conversation.Proposal ?? throw new HiringConflictException();
        var draft = target.Opening.ToDraft();
        var requirements = proposal.Requirements.ToList();
        var scale = conversation.RatingScale.ToArray();
        if (proposal.Scope is { } scope)
        {
            var references = new OpeningScopeReferences(
                conversation.Catalogue,
                conversation.TypeCatalogue
            );
            if (scope.OpeningType is { } selection)
                await EnsureObservedTypeAsync(
                    draft,
                    selection,
                    references.ResolveProposalSource(scope),
                    cancellationToken
                );

            // Saved selections resolve under the locks above, exactly as adoption keeps them.
            var source = await sources.ResolveProposalAsync(
                references,
                scope,
                draft.Requirements,
                cancellationToken
            );
            EnsureReviewed(proposal, source, reviewed, scale);

            var applied = await criteria.ApplyAsync(
                scope.AdditionalCriteria.Select(x => x.Criterion).ToArray(),
                references.Criteria,
                conversation.Id,
                cancellationToken
            );
            for (var index = 0; index < applied.Count; index++)
            {
                var expectation = scope.AdditionalCriteria[index];
                requirements.Add(
                    new(
                        applied[index].CriterionSlug!,
                        expectation.TargetLevelKey,
                        expectation.Priority,
                        expectation.AssessmentNotes,
                        false
                    )
                );
            }

            draft = draft with
            {
                OpeningType = scope.OpeningType is null
                    ? null
                    : new(scope.OpeningType.Slug, scope.OpeningType.Revision),
                AdditionalCriteria = applied
                    .Select(x => new OpeningTypeCriterionReference(
                        x.CriterionSlug!,
                        x.Revision!.Value
                    ))
                    .ToArray(),
            };
            proposal = proposal with
            {
                Scope = scope with
                {
                    AdditionalCriteria = scope
                        .AdditionalCriteria.Select(
                            (item, index) => item with { Criterion = applied[index] }
                        )
                        .ToArray(),
                },
            };
        }
        else
        {
            EnsureReviewed(proposal, target.Detail.Source, reviewed, scale);
        }

        var content = draft with
        {
            Name = proposal.Name,
            Description = proposal.Description,
            Requirements = draft
                .Requirements.Where(x => !requirements.Any(y => y.CriterionSlug == x.CriterionSlug))
                .Concat(
                    requirements.Select(requirement =>
                        requirement with
                        {
                            RevisionOverride = draft
                                .Requirements.SingleOrDefault(existing =>
                                    existing.CriterionSlug == requirement.CriterionSlug
                                )
                                ?.RevisionOverride,
                        }
                    )
                )
                .ToArray(),
        };
        var detail = await authoring.ApplyProposalAsync(
            target,
            content,
            conversation.Id,
            cancellationToken
        );
        return new(detail, proposal);
    }

    /// <summary>Locks the proposed type and its criteria, then compares them with the observed revision.</summary>
    private async Task EnsureObservedTypeAsync(
        OpeningDraft draft,
        OpeningTypeSuggestion selection,
        OpeningSource observed,
        CancellationToken cancellationToken
    )
    {
        var currentVersion = await definitionLocks.LockOpeningTypeForReadAsync(
            selection.Slug,
            cancellationToken
        );
        if (currentVersion != selection.ExpectedVersion)
            throw new HiringConflictException();

        // A criterion draft can change without advancing the type aggregate's version.
        var currentDraft = draft with
        {
            OpeningType = new(selection.Slug, selection.Revision),
            AdditionalCriteria = [],
            // Compare the observed type itself; manual revision selections belong to this Opening.
            Requirements = [],
        };
        await sources.LockAsync([currentDraft], cancellationToken);
        var currentSource = await sources.ResolveAsync(currentDraft, cancellationToken);
        var observedType = observed with
        {
            Criteria = observed.Criteria.Where(x => x.IsInherited).ToArray(),
        };
        if (OpeningSources.Version(currentSource) != OpeningSources.Version(observedType))
            throw new HiringConflictException();
    }

    /// <summary>Adopts only the exact rubric shown for review; a changed rubric needs a new review.</summary>
    private static void EnsureReviewed(
        OpeningProposal proposal,
        OpeningSource source,
        OpeningSource reviewed,
        IReadOnlyList<RatingScaleLevel> scale
    )
    {
        if (OpeningSources.Version(source) != OpeningSources.Version(reviewed))
            throw new HiringConflictException();

        OpeningProposalRules.Validate(proposal, source, scale);
    }
}

internal sealed record OpeningProposalApplicationResult(
    OpeningDetail Opening,
    OpeningProposal Proposal
);
