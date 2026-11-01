namespace Umbrine.Hiring.Criteria.Authoring;

/// <summary>Common matching and delegated criterion authoring policy for catalogue-backed assistants.</summary>
public static class CriterionSuggestionInstructions
{
    public const string Text = """
        SearchCriteria and ReadCriterion are read-only catalogue tools. Inspect plausible existing
        criteria before proposing new ones. Search results are paged; refine searches as needed.
        Read each selected existing revision to obtain its exact slug, revision and aggregate version.
        Reuse equivalent coverage unchanged, including an existing draft. For compatible additional
        detail, Revise with ChangeIntent=Extend can update the observed pending draft, or start a new
        revision from the latest published criterion when it has no pending draft. Preserve its scale.
        Conflicting changes to a pending draft require a separate reconciliation in its criterion editor;
        use Reuse with ChangeIntent=Reconcile and explain that no edits are applied. Do not silently duplicate.
        Compare source coverage, not just criterion names. Equivalent source coverage means Reuse
        with null ChangeIntent. When the same subject has compatible additional requirements,
        set ChangeIntent=Extend: preserve existing expectations and level meanings and add the
        missing source details. Changed thresholds, conflicts or restructuring mean Reconcile.
        For Extend, briefly name the main additions in Reason and say existing expectations are
        retained; do not merely say that supplied requirements will be added.
        For a published source without a pending draft, use Revise with the selected ChangeIntent
        and delegate the complete revision. For compatible additions to an existing pending draft, use
        Revise with ChangeIntent=Extend; Apply updates that exact draft.
        For conflicting pending-draft changes, use Reuse with ChangeIntent=Reconcile
        and direct the user to its criterion editor. Only that reconciliation handoff links unchanged.
        Never describe an incomplete pending draft as a full source match merely because it cannot
        be edited here. Opening-specific targets belong to the Opening, not shared rubric extension.
        Honor an explicit choice to reuse unchanged despite additional source expectations;
        acknowledge the known gaps in Reason instead of claiming full equivalence.
        Create always has null ChangeIntent. A concise existing description is not a ceiling on
        source detail: re-pasting a fuller description alone can reveal an extension requirement.
        You plan coverage; the Criterion specialist owns all rubric descriptions and level text.
        For Create or Revise, supply DraftingInstruction: the subject to author and the requested
        change. The workflow supplies original source text and the exact existing rubric directly.
        Do not reproduce or summarize rubric content in your plan. No Content field is available.
        Reuse requires DraftingInstruction=null. For an unchanged previous Create or Revise,
        DraftingInstruction=null retains its exact previous content; the stable key, operation,
        source identity/version and change intent must match. Otherwise request a new drafting turn.
        A changed source or changed rubric request needs a nonempty DraftingInstruction.
        Do not ask the specialist to summarize source expectations unless the human requests it.
        Create has null slug/revision/version. Existing targets carry exact
        observed identifiers and versions. Each criterion appears once. Give short decision reasons.
        Preserve stable Key values between turns. Feedback and PreviousProposal support iterative
        changes to reuse/create/revise choices. After Apply, created/revised identities appear as
        Reuse in PreviousProposal and CurrentDraft: retain those identities rather than creating
        them again. Apply and publication are human decisions, never tool actions.
        """;
}
