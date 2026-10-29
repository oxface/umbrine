# Folio integration and retained evidence

## Source and status

Folio's documentation pauses standalone development and cloud rollout as of **13 October 2026**, preserves local use, and intends Hiring for later integration into a separate company operations platform. The source documents use **CompanyOps** as the working name for that platform; the chosen name is now **Umbrine**.

This context was read on **14 October 2026** from the local Folio checkout on `chore/companyops-handoff`, at commit `79935d14b324e5d875fee77de4cc5d788438f2ac`. The main handoff is [docs/companyops.md](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/companyops.md), with remaining work in [docs/plans/companyops-closeout.md](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/plans/companyops-closeout.md).

CompanyOps is Folio's historical working name for Umbrine. The original inspection and the focused recheck below are dated evidence; Folio conventions remain reference material rather than automatic Umbrine rules.

### Local source recheck on 20 October 2026

The local checkout was clean on `chore/companyops-handoff` at the same commit, `79935d14b324e5d875fee77de4cc5d788438f2ac`. A focused source check confirmed the maintained [interviewer walkthrough](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/user-guide/hiring.md): requirements, candidate/context preparation, interview planning/capture and a reviewed debrief/assessment.

The [assisted-authoring operation registry](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/apps/server/Modules/Hiring/AssistedAuthoring/InferenceOperations.cs) binds concrete operations for role profiles, Openings, Skills, Questions, Work Samples, Blueprints, candidate briefs and debriefs. The [interview contract](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/hiring/interviews.md) describes shared candidate preparation with independent private assessments and explicitly completed reports; it does not supply a combined panel decision.

This is source-level implementation evidence. No runtime/model evaluation or deployment check was performed, and candidate artifacts were not inspected. The founder reports active use; the exact Umbrine v1 workflow and AI selection belong to the [current scope pass](../release-scope.md#v1-priorities-and-scope-definition). Umbrine's existing independent-feedback and approver-progression rules retain authority over its Hiring behavior.

### Plan and brief inputs checked on 21 October 2026

The checkout remained clean at the same commit. Folio's [reusable-plan generation contract](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/shared/Folio.Inference/InterviewBlueprintGenerationContract.cs) uses Opening requirements and interviewer role, focus, duration and guidance without a candidate input. Per-candidate preparation selects a saved plan; this does not make that reusable plan candidate-specific.

The [candidate-brief product contract](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/product.md#L134) uses candidate notes/documents and the Opening, explicitly excluding Blueprint focus. Umbrine's plan-context decision belongs to its [selected preparation scope](02-v1-scope.md#preparation-outputs).

## Domain assets and boundaries

Folio already describes an implemented workflow from Opening requirements through Candidate Cases and interviews to evidence-backed reports. Its domain includes reusable Skills and proficiency definitions, Role profiles, Interview Blueprints, Questions and Work Samples, candidate preparation, interview capture, briefs and debriefs.

Folio's review warnings are advisory. Umbrine's performance review business approval is a separate, explicit domain requirement; the Hiring workflow should not determine those approval rules. Likewise, Hiring recommendation scales and proficiency definitions should not become universal employee grades.

Source metadata, private originals, retention rules and evidence references are useful integration assets. Actual candidate documents, credentials, evaluation captures and deployment state remain outside the product repository. The [product contract](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/product.md), [domain glossary](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/domain.md) and [Hiring references](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/hiring/README.md) own the detailed behavior.

Human authority and manual authoring are captured in [shared AI behavior](../platform/02-ai-assistance.md). Umbrine has since established separate [Hiring definitions](02-definitions.md) and [candidate/consideration ownership](02-assessment.md#candidates-across-openings); Folio's names and Case-per-Opening design are not mandatory.

## Integration questions still open

- Select the concrete Hiring components to adopt and which remain separately maintained. Hiring now follows essential organization/people setup in the [v1 priority sequence](../release-scope.md#v1-priorities-and-scope-definition); exact adoption boundaries remain open. The [Growth/Employee journey](../growth/02-first-internal-journey.md) retains its own requirements.
- Map the [selected reusable Folio content](02-v1-scope.md#initial-folio-transfer), its organization ownership and relevant source/revision context into Umbrine Hiring. The initial transfer defers historical candidate interviews and assessments; broader identity/history migration is a separate future choice. Folio Workspace does not become a second tenant model.
- Select reusable UI, revision, inference and test assets with explicit dependencies and migration ownership. [Architecture reuse evidence](../architecture/research/03-reuse-evidence.md) preserves the relevant implementation references and limits.
- Design candidate/person linking and permitted source handoff without turning Hiring conclusions into approved Growth assessments or exposing private interview material.

Module-owned schemas/writes/migrations, Operator allowance administration and shared-library lifecycle boundaries already have starting directions in [module architecture](../architecture/03-structure-and-stack.md). Exact adoption interfaces and migration paths remain open; those broad ownership questions need not remain an undifferentiated appendix checklist.

## Folio closeout ownership

At the recorded source revision, owner review/merge, resource cleanup and repository archiving remained pending. Its 13 October cleanup inventory and preservation of local data/tenant directories stay owned by the linked Folio closeout plan. This cleanup does not recheck or perform those operations.
