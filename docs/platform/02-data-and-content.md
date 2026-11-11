# Business content, imports and exports

Business modules own their records and apply their rules to attachments, imports, exports and history. Shared presentation or file formats do not merge that ownership.

## Attachments and definition content

Start with documents, images and other supported attachments owned by business records, alongside external references where useful. A separate browsable organization document library is deferred. A lightweight Markdown library remains a possible later capability; recreating a broad document-management platform or integrating SharePoint is not an initial requirement. Exact supported upload formats and limits belong to detailed design.

Some content belongs in the business definition itself. A role/seniority definition may include narrative responsibilities and expectations alongside its skill rubric requirements. The working proposal is to support authored narrative content, potentially Markdown, within the relevant definition/revision instead of requiring a standalone document library merely to hold that description. Shared authoring components do not imply shared business ownership.

## Inference sources

Only text is an initial inference source. Users may select a document as context while the system supplies text extracted from it, rather than sending the original file to the model. Prepare extraction on upload or shortly afterward, following the Folio experience described by the founder. Retain the distinction between the original attachment and its derived text; preserve their source relationship and which text an inference run actually used. Reuse must respect the source's permissions and the feature's context-selection rules.

Users should be able to inspect the text available for inference and see when extraction is unavailable or unsuccessful. A stored attachment need not be usable as an inference source, and extraction failure should not silently appear as complete source coverage. The initial source-format target is TXT/Markdown plus text extraction from common PDF and DOCX documents. These document formats are inference sources, not structured business-data import formats. Uploading an image does not itself commit to OCR; audio/video transcription and direct multimodal inference are not selected. Extraction timing, parsers, supported document variants, correction behavior and technical storage details are deferred.

## Import and onboarding

Use Umbrine-defined, versioned CSV templates for structured business-data import rather than trying to accept every customer's structure directly. Initial customer-specific conversion can be internal migration work using scripts or adapters that produce the supported format. Nested definitions and relationships may use separate related CSV datasets rather than requiring another general import format. Exact columns and relationships await implementation needs. A general-purpose mapping UI, automatic external business-data synchronization and a connector catalog are not selected.

The following baseline import categories are required for the [first deployed release](../release-scope.md#agreed-additional-workflows):

- Personnel and projects/customer accounts.
- Organization structure, managers/reporting relationships, department affiliations, project assignments and project/account relationships. These are several typed relationships, not one universal hierarchy.

Growth framework setup uses [manual entry and copy-paste](../growth/02-development.md#framework-publication) in v1. File/spreadsheet imports for skills, rubrics, tags and target profiles are not release prerequisites. A manually recorded, independently confirmed [starting baseline](../growth/02-development.md#starting-from-previous-assessments) retains external provenance without importing or reconstructing a historical review workflow.

Dedicated [Hiring content transfer](../hiring/02-v1-scope.md#deferred-recruitment-management-direction), including reusable Folio material if needed, is deferred beyond the completed interviewer slice. Pasted notes support current reviewed authoring. Import tooling, exact mappings/formats and historical candidate/assessment migration remain separate scope.

Prioritize definitions and current baseline records/relationships. An active assignment can retain its real start date without recreating every event in the previous system. Historical performance reviews and full workflow-history reconstruction are deferred; add a concrete historical import when a customer needs it rather than providing a universal history importer in anticipation. Retained legacy reports/attachments and imported historical outcomes are possible later alternatives to replaying native approval workflows. Imported provenance must remain distinguishable from actions actually performed in Umbrine.

Migration of active performance reviews and other in-flight workflows is not part of the initial generic import commitment. Plan the transition with each customer: finishing existing work in the previous system, consciously starting a new process in Umbrine, or undertaking a specific supported migration are alternatives. Customer-specific onboarding work can remain outside the self-service product, without inventing past approvals or bypassing the owning module's invariants. Do not require people to replay completed business decisions merely to populate Umbrine.

For iterative onboarding, plan validation/preview, useful row/reference errors and stable source-key mapping so correction and repeat import do not create duplicates. Start with a representative customer sample before estimating or committing to migration duration; headcount alone does not determine conversion complexity.

### Repeat imports and corrections

Authorized repeat imports update matched existing baseline records and relationships for supported corrections. Rows omitted from the file leave existing data unchanged; omission does not request deletion, archival or the ending of a relationship. For example, importing corrected department affiliations for two employees updates those affiliations without removing everyone else's.

Imported changes follow normal permissions, owning-module validation and [business-audit rules](02-shared-conventions.md#business-audit) within a trusted organization context. Personnel import must not silently establish authenticated account links by email. Exact supported corrections, cross-file dependencies, batch/transaction behavior and operational ownership need detailed design.

### Baseline import acceptance cases

These expected outcomes exercise the selected baseline/import-correction direction rather than executed tests or a complete import specification. Casey is authorized to import the relevant records in Aster. Examples use supported versioned CSV templates, trusted organization context, stable source keys and satisfied reference prerequisites. A correction is tested only when it is explicitly supported by the chosen template; exact columns, processing order and batch failure behavior remain open.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| IMP-01: populate current baseline data | Casey imports valid supported datasets for people, structure/dated relationships and projects/accounts/assignments. | Create the corresponding records and typed relationships under their owning modules, without merging them into one universal hierarchy. Imported provenance remains distinguishable from business actions performed in Umbrine. | [Baseline categories/provenance](#import-and-onboarding) |
| IMP-02: repeat matched data | Casey imports the same supported records again using their stable source-key mappings. | Match existing records rather than creating duplicates. Repetition alone does not invent additional relationship periods or business decisions. | [Iterative import](#import-and-onboarding), [matched updates](#repeat-imports-and-corrections) |
| IMP-03: apply a supported correction | The template supports the department-affiliation correction. Casey imports corrected affiliations for Riley and Alex, omitting Taylor and unrelated records. | Update the matched supported relationships through owning validation/permissions and retain attributable history. Omission leaves Taylor and unrelated records unchanged; it requests no deletion, archival or relationship ending. | [Repeat corrections/omission](#repeat-imports-and-corrections) |
| IMP-04: preserve authorization boundaries | A file contains a person's email matching an application account, or Casey attempts a change outside the granted scope. | Do not establish a Personnel/account link merely by matching email. Import does not bypass record permissions or owning-module invariants; the out-of-scope change is not authorized. This case selects no partial-success/rollback behavior for the rest of a batch. | [Import authority/linking](#repeat-imports-and-corrections), [trusted linking](../personnel/02-people-and-relationships.md#person-records-and-account-linking) |
| IMP-05: retain baseline provenance | A supported current assignment is imported with its real start date from the earlier system. | Retain that date and imported provenance without fabricating native past approvals or reconstructing a full workflow history. An import of baseline records does not migrate an active performance review through this generic path. | [Baseline/history boundary](#import-and-onboarding) |
| IMP-06: inspect validation feedback | Casey previews input containing an invalid reference before applying supported data. | Provide useful row/reference feedback for correction under the planned validation/preview direction. This does not define dataset ordering, batch atomicity or which valid rows may be applied after an error. | [Validation/preview direction](#import-and-onboarding) |

These cases do not expand the separately scoped [Folio transfer](../hiring/02-v1-scope.md#deferred-recruitment-management-direction), historical/in-flight migration or export implementation. The owning open questions retain exact supported corrections and operational/error-repair behavior.

## Export direction and pending research

Reading results within Umbrine is sufficient initially; broad export implementation is not a launch prerequisite. Establish a finite file-format direction early: CSV for structured imports and tabular exports; Markdown for selected readable record/report exports later; TXT/Markdown and extracted PDF/DOCX text for inference sources. PDF/DOCX report generation, native spreadsheets and additional structured interchange formats are not selected.

The export direction is a consistent action on business lists and relevant record forms: CSV for intentionally designed datasets, optionally authored Markdown presentation for a record/result. A complex export may be a package of related CSV files with explicit reference fields. Umbrine defines these structures and evolves them through customer feedback. This is a product convention to investigate, not a requirement to automatically serialize every object graph or deliver every export in the first release. Sharing an export format does not automatically promise that all exports can be reimported without conversion.

Add an early export-capabilities research slice covering common UI behavior, module ownership of exported fields/relationships, access-controlled rows and fields, list filter/page semantics, source identifiers, compatibility with supported import templates and readable Markdown outputs. Select the smallest useful convention through concrete examples; no universal export engine is chosen.

Export research is planned, not completed. It remains separate from the completed broad discussion pass and does not make broad export implementation a launch prerequisite.

## Historical definitions and removal

Processes retain the exact definition revisions assigned when the work began. Publishing a new definition does not update those references automatically. Adopting another revision is explicit and restarts the affected process, preserving the previous attempt and its decisions. Detailed restart rules belong to each workflow.

Prefer hard deletion when the domain permits it, primarily for unused or mistaken items; otherwise archive. Owned revision snapshots may be removed with an unused item. Other dependent business data and retained references prevent deletion. Archived records are excluded from ordinary lists and new selections, while authorized historical references remain resolvable.

The owning module defines removal eligibility and reports whether removal deleted or archived the item. Separate business-audit records have their own retention policy. [Technical storage/removal design](../architecture/03-inference-and-data.md#revision-storage-and-removal) owns the starting persistence pattern and constraint behavior.

## Open questions

Upload formats/limits and extraction variants, timing and correction behavior remain detailed design. Repeat-import correction and omitted-row behavior are agreed [above](#repeat-imports-and-corrections); exact supported corrections, import columns, related datasets, cross-file dependencies, transaction/batch boundaries and operational ownership remain undecided. Export research must establish concrete datasets, filters/page semantics, field/row permissions, identifiers and supported import compatibility before selecting a shared convention.
