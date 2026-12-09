# Business content, imports and exports

Business modules own their records and apply their rules to attachments, imports, exports and history. Shared presentation or file formats do not merge that ownership.

## Attachments and definition content

Start with documents, images and other supported attachments owned by business records, alongside external references where useful. A separate browsable organization document library is deferred. A lightweight Markdown library remains a possible later capability; recreating a broad document-management platform or integrating SharePoint is not an initial requirement. Exact supported upload formats and limits belong to detailed design.

Some content belongs in the business definition itself. A role/seniority definition may include narrative responsibilities and expectations alongside its skill rubric requirements. The working proposal is to support authored narrative content, potentially Markdown, within the relevant definition/revision instead of requiring a standalone document library merely to hold that description. Shared authoring components do not imply shared business ownership.

## Inference sources

Only text is an initial inference source. Users may select a document as context while the system supplies text extracted from it, rather than sending the original file to the model. Prepare extraction on upload or shortly afterward. Retain the distinction between the original attachment and its derived text; preserve their source relationship and which text an inference run actually used. Reuse must respect the source's permissions and the feature's context-selection rules.

Users should be able to inspect the text available for inference and see when extraction is unavailable or unsuccessful. A stored attachment need not be usable as an inference source, and extraction failure should not silently appear as complete source coverage. The initial source-format target is TXT/Markdown plus text extraction from common PDF and DOCX documents. These document formats are inference sources, not structured business-data import formats. Uploading an image does not itself commit to OCR; audio/video transcription and direct multimodal inference are not selected. Extraction timing, parsers, supported document variants, correction behavior and technical storage details are deferred.

## Import and onboarding

Use Umbrine-defined, versioned CSV templates for structured business-data import rather than trying to accept every customer's structure directly. Initial customer-specific conversion can be internal migration work using scripts or adapters that produce the supported format. Nested definitions and relationships may use separate related CSV datasets rather than requiring another general import format. Exact columns and relationships await implementation needs. A general-purpose mapping UI, automatic external business-data synchronization and a connector catalog are not selected.

The following baseline import categories are required for the [first deployed release](../release-scope.md#agreed-additional-workflows):

- Personnel and projects/customer accounts.
- Organization structure, managers/reporting relationships, department affiliations, project assignments and project/account relationships. These are several typed relationships, not one universal hierarchy.

Growth framework setup uses [manual entry and copy-paste](../growth/02-development.md#framework-publication) in v1. File/spreadsheet imports for skills, rubrics, tags and target profiles are not release prerequisites. A manually recorded, independently confirmed [starting baseline](../growth/02-development.md#starting-from-previous-assessments) retains external provenance without importing or reconstructing a historical review workflow.

Dedicated [Hiring content transfer](../hiring/02-v1-scope.md#internal-workflow-and-deferred-direction), including reusable material from another system if needed, is deferred beyond the completed interviewer slice. Pasted notes support current reviewed authoring. Import tooling, exact mappings/formats and historical candidate/assessment migration remain separate scope.

Use the [baseline import runbook](03-baseline-import-runbook.md) to stage multiple files and resume customer migrations.

Prioritize definitions and current baseline records/relationships. An active assignment can retain its real start date without recreating every event in the previous system. Historical performance reviews and full workflow-history reconstruction are deferred; add a concrete historical import when a customer needs it rather than providing a universal history importer in anticipation. Retained legacy reports/attachments and imported historical outcomes are possible later alternatives to replaying native approval workflows. Imported provenance must remain distinguishable from actions actually performed in Umbrine.

Migration of active performance reviews and other in-flight workflows is not part of the initial generic import commitment. Plan the transition with each customer: finishing existing work in the previous system, consciously starting a new process in Umbrine, or undertaking a specific supported migration are alternatives. Customer-specific onboarding work can remain outside the self-service product, without inventing past approvals or bypassing the owning module's invariants. Do not require people to replay completed business decisions merely to populate Umbrine.

For iterative onboarding, plan validation/preview, useful row/reference errors and stable source-key mapping so correction and repeat import do not create duplicates. Start with a representative customer sample before estimating or committing to migration duration; headcount alone does not determine conversion complexity.

### Personnel and Structure templates

Open **Import CSV → Import people from CSV** under **Personnel → People**, or **Import structure from CSV**
under **Organization → Structure**. Each panel provides a versioned CSV header to download.
Use UTF-8 and include up to 250 data records and 131,072 characters per file. Blank lines do not
count as records. Quote a field containing commas and double its embedded quotation marks.

| V1 template columns | Creates and supported corrections |
| --- | --- |
| `person_source_key_v1,display_name,contact_email` | Record a person's profile, or change the name and optional contact email of a previously imported profile. Clear the email with an empty field. Review or apply any unapplied edits before importing changes into that profile. |
| `structure_source_key_v1,kind,name,parent_source_key` | Create a `BusinessUnit`, `Department`, or `Location`, or revise a previously imported active definition's name and optional parent. A parent key must identify an active imported unit, and new parents must appear before their children. An empty parent makes a unit a root. Locations have no parent. A repeat import keeps the definition's kind. |

Each source key is unique in its organization and dataset and is case sensitive. Reuse the same
key for the same source record. The templates match previously imported records by key. Personnel
account links and employment stay under their existing workflows, and Personnel and Structure
records created manually retain their own identities.

**Preview import** classifies each record as a create, update, unchanged, or error without saving.
**Apply import** revalidates the file and the reviewed versions, then commits the full valid file
with attributable import history. A validation error prevents applying the file, and a concurrent
change can require a new preview. Omitting a record leaves it as it was. Imports require the
corresponding **Manage people** or **Manage organization structure** business grant.

### Dated affiliations and manager templates

From **Personnel → People → Import CSV**, choose **Import affiliations from CSV** or **Import
manager assignments from CSV**. Use the source keys from previously imported Personnel profiles
and structure definitions. Each relationship row has its own stable source key. Dates use
`YYYY-MM-DD` and both ends are inclusive. Leave the end date blank for an open period.

| V1 template columns | Authority and period |
| --- | --- |
| `affiliation_source_key_v1,person_source_key,structure_source_key,starts_on,ends_on` | **Manage Personnel affiliations** plus Personnel viewing authority. Each person can have one unit and one location on a day. Structure references must be active. |
| `manager_assignment_source_key_v1,person_source_key,manager_source_key,starts_on,ends_on` | **Assign direct managers** plus Personnel viewing authority. Each person can have one manager on a day. Self-assignment and any management cycle effective on a shared date are invalid. |

The preview checks the complete resulting schedule, including existing periods omitted from the
file. To import a transfer, set the explicit end date of the earlier period and the explicit start
date of the later one. A correction can change the target and end date of a matched imported
period. The person, start date, and affiliation kind stay fixed for its key. Use the Personnel
timeline to resolve cancelled periods or periods with dependent recorded handovers.

Applying a valid preview records the whole file and its import history together. It preserves
omitted periods and rejects stale previews. Manager changes also refresh the existing onboarding
direct-manager activity when it depends on an affected timeline.

### Verified employment template

From **Personnel → People → Import CSV**, choose **Import verified employment from CSV**. Import
the Personnel profiles first, then match one row per person by their case-sensitive profile source
key. Download the versioned header `person_source_key_v1,starts_on,verification_source`. Use
`YYYY-MM-DD` and one of `EmploymentAgreement`, `PreviousHrSystem`, or `OtherPersonnelRecord`.
The [Personnel employment rules](../personnel/02-onboarding-and-offboarding.md#recording-the-employment-end)
own the authority, date, conflict and replay rules for these records.

### Projects templates

In **Projects → Customer accounts**, choose **Import customer accounts from CSV**. Under
**Projects → Import CSV**, import the projects before their dated assignments. Import the
referenced Personnel profiles through **Personnel → People** before importing assignments.
Each panel offers its versioned header for download and uses the same file limits and atomic
preview-and-apply workflow as Personnel and Structure.

| V1 template columns | Authority and supported changes |
| --- | --- |
| `customer_account_source_key_v1,name` | **Manage customer accounts and projects**. Create a customer account or correct an open imported account's name. |
| `project_source_key_v1,name,customer_account_source_key` | **Manage customer accounts and projects**. Create a project under an open imported account, or leave the account key blank for an internal project. Correct an active imported project's name using its original account link. |
| `project_assignment_source_key_v1,project_source_key,person_source_key,responsibility,starts_on,ends_on` | **Manage project assignments and teams**. Create dated individual assignments for active imported projects. Correct the responsibility and end date on a matched assignment while keeping its original project, person and start date. |

Assignment dates use `YYYY-MM-DD` and both dates count. Leave the end date blank for an
ongoing assignment. The imported dates are available to Time Reporting through the normal
project assignment rules. Replaying an identical file leaves records and history unchanged.
Applying a changed file records an attributable import event for each created or corrected
record.

### Repeat imports and corrections

Authorized repeat imports update matched existing baseline records and relationships for supported corrections. Rows omitted from the file leave existing data unchanged; omission does not request deletion, archival or the ending of a relationship. For example, importing corrected department affiliations for two employees updates those affiliations without removing everyone else's.

Imported changes follow normal permissions, owning-module validation and [business-audit rules](02-shared-conventions.md#business-audit) within a trusted organization context. Personnel import must not silently establish authenticated account links by email. Use the prerequisites and supported corrections documented for the selected template.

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

These cases do not expand the separately scoped [Hiring content transfer](../hiring/02-v1-scope.md#internal-workflow-and-deferred-direction), historical/in-flight migration or export implementation. The owning open questions retain exact supported corrections and operational/error-repair behavior.

## Export direction and pending research

Reading results within Umbrine is sufficient initially; broad export implementation is not a launch prerequisite. Establish a finite file-format direction early: CSV for structured imports and tabular exports; Markdown for selected readable record/report exports later; TXT/Markdown and extracted PDF/DOCX text for inference sources. PDF/DOCX report generation, native spreadsheets and additional structured interchange formats are not selected.

The export direction is a consistent action on business lists and relevant record forms: CSV for intentionally designed datasets, optionally authored Markdown presentation for a record/result. A complex export may be a package of related CSV files with explicit reference fields. Umbrine defines these structures and evolves them through customer feedback. This is a product convention to investigate, not a requirement to automatically serialize every object graph or deliver every export in the first release. Sharing an export format does not automatically promise that all exports can be reimported without conversion.

Add an early export-capabilities research slice covering common UI behavior, module ownership of exported fields/relationships, access-controlled rows and fields, list filter/page semantics, source identifiers, compatibility with supported import templates and readable Markdown outputs. Select the smallest useful convention through concrete examples; no universal export engine is chosen.

Export research is planned, not completed. It does not make broad export implementation a launch prerequisite.

## Historical definitions and removal

Processes retain the exact definition revisions assigned when the work began. Publishing a new definition does not update those references automatically. Adopting another revision is explicit and restarts the affected process, preserving the previous attempt and its decisions. Detailed restart rules belong to each workflow.

Prefer hard deletion when the domain permits it, primarily for unused or mistaken items; otherwise archive. Owned revision snapshots may be removed with an unused item. Other dependent business data and retained references prevent deletion. Archived records are excluded from ordinary lists and new selections, while authorized historical references remain resolvable.

The owning module defines removal eligibility and reports whether removal deleted or archived the item. Separate business-audit records have their own retention policy. Private AI conversations, history and checkpoints are outside this removal model: v1 retains them indefinitely, and a purge is future work designed with Hiring candidate erasure ([retention](../architecture/implementation/03-agent-persistence-implementation.md#retention-and-erasure)). [Technical storage/removal design](../architecture/03-inference-and-data.md#revision-storage-and-removal) owns the starting persistence pattern and constraint behavior.

## Open questions

Upload formats/limits and extraction variants, timing and correction behavior remain detailed design. Repeat-import correction and omitted-row behavior are agreed [above](#repeat-imports-and-corrections); exact supported corrections, import columns, related datasets, cross-file dependencies, transaction/batch boundaries and operational ownership remain undecided. Export research must establish concrete datasets, filters/page semantics, field/row permissions, identifiers and supported import compatibility before selecting a shared convention.
