# People and account links

Keep employee records independently of accounts, then connect each person to the account they use.
Use a CSV import to set up or update existing records in batches.

## Create or update a person {#profiles}

Open **Personnel → People**. Create a person or reuse an existing record, then edit the profile.
Draft changes save automatically. Choose **Apply profile** to update the recorded person data.
Saving a draft alone does not apply it.

Contact email is part of the profile. It does not send an invitation or link an application account.

## Import people from CSV {#import}

In **People**, select **Import CSV → Import people from CSV** and download the template. Include a stable source
key, the name, and an optional contact email for each person. Preview the rows before applying.
All row errors must be fixed before the file can be applied.

Use the same source key to change a previously imported profile. Omitted profiles stay as they
are, and existing draft edits must be reviewed before importing changes. Account links stay under
the **Application account** tab. Imported changes appear in the person's History.

## Export people to CSV {#export}

With **Manage people**, choose **Export all people (CSV)** in **People** to download one file. It
has one row for each person with a recorded profile: an ID, the source key from the import if there
is one, the name and the contact email.

The file always holds all of these people. Search, filters and hidden columns do not change it.
These are left out:

- Draft changes that were not applied. The file shows the last recorded values.
- People whose profile was never applied.

A name or other text in the file can contain an extra apostrophe, so that a spreadsheet does not
run the text as a formula. It stands before a sign such as `=` or `+` at the start of the text, or
where a new cell could start inside it, such as after a semicolon.

One file holds up to 5,000 people. Above that, no file is created. You cannot import the exported
file again. Use the [import template](#help-import) instead.

The file contains personal data. After the download, Umbrine cannot protect, correct or delete it.
Keep it where only the right people can open it, share it only when necessary and delete it when
you no longer need it. Umbrine records who exported people and when, but not the content.

## Import verified employment {#employment-import}

Use bulk employment import to import employment start dates for existing employees. To bulk
import employment start dates, apply the [people import](#help-import) first. Import existing
employees' applied profiles before preparing their initial hire dates. An operator with **Manage people** can then choose **Import CSV →
Import verified employment from CSV** and download the template. Use one row per Personnel source
key, the verified first day as `YYYY-MM-DD`, and `EmploymentAgreement`, `PreviousHrSystem`, or
`OtherPersonnelRecord` as the verification source.

Keep each batch to 250 data rows and 131,072 UTF-16 code units, including the header. For example,
split 330 employees into files of 200 and 130 rows. Preview and apply each file separately. A
matching period appears as **Unchanged** and shows any recorded end date. After an uncertain Apply,
[preview the exact same file again](#help-resume-import) before proceeding.

If an employment CSV contains a conflicting start date, open **Employment** on the person's
profile and compare the verified start date and verification source with the authoritative record.
Correct an inaccurate CSV using the same source key, then preview again. If the recorded period
is disputed, hold the row, preview the remaining rows as a new batch and ask responsible HR to
[propose a verified employment correction](#help-correct-verified-employment). Use **Record
employment end** for a confirmed departure with its actual last day.

## Resume import batches {#resume-import}

Keep a progress ledger with the staged CSV files. Use `progress.csv` from your staged batch
pack if it includes one. Import people and
[structure definitions](/organization/structure#help-import) before affiliations and managers.
Import customer accounts and projects before [project assignments](/projects/setup#help-csv-import).
Mark each file applied when the portal confirms it.

If a response was lost, preview the exact same file again. When all rows are unchanged, mark
the batch applied in the ledger and record when you verified it. If the preview proposes creates or updates, check the
previous attempt and any edits made since then before applying. If a file has row errors, fix the
rows with their original source keys and preview the corrected file again.

Continue at the first unconfirmed batch. Apply each valid preview, then update the ledger so the next operator can resume from the same place.

## Import dated affiliations and managers {#relationship-import}

Import the people and structure definitions first, then choose the relationship template under
**Import CSV**. Reference those records by source key. Use `YYYY-MM-DD` for the first and last
days. A blank last day keeps the period open.

Use each relationship's own source key to correct its unit, location, manager, or end date.
Preview the whole file before applying. Overlaps and management cycles block the file. Include
the earlier period's corrected end date when an imported transfer needs to close it. The
**Affiliations**, **Managers**, and **History** tabs show the resulting periods and import history.

## Link the correct account {#account-links}

1. Ensure the person is an active member of the organization.
2. Open the applied Personnel record's **Application account** tab.
3. Choose **Link account**, select that person's organization account and confirm.

Account-link management requires its own permission. Linking does not grant business permissions
or change membership. If the member is not available in the selector, check active membership and
whether their account is already linked.

## Suggest a project manager for leave approval {#leave-approvers}

In **Projects**, open a project and choose **General → Change project manager**. Select a linked
Personnel profile and save. To remove the designation, select **No project manager assigned**.

When an employee enters dates for a planned leave request, **Employee → Leave** suggests managers
from assignments that overlap those dates. Each suggestion names the relevant projects. Managers
need leave approval permission to appear. The employee can add a suggestion or select another
eligible person from **Add an approver**.

## Correct a link {#changes}

Use **Unlink account** with a reason, then explicitly establish the intended new link. The person,
account and earlier history remain. Existing workflow relationships do not silently transfer to
a replacement account; their owning workflows check the current identities.

## Assign People Partner responsibility {#responsibility}

The person's People Partner assignment records who is responsible for them. It is separate from
permission roles and does not itself grant access. Growth mentor/reader assignments are managed
in [Growth → Mentoring](/growth/mentoring), independently of this HR relationship.

## Confirmed skills

The **Confirmed skills** tab shows explicit approved [performance review outcomes](../growth/performance-reviews#help-current-standing). It preserves withdrawals and exposes no private assessor feedback. Planning baselines and historical transcriptions are separate provisional sources.

## Assign job profiles {#job-profiles}

Open the person's **Job profiles** tab and choose **Assign profile**. Select a published job profile, effective dates and a reason. Job title and career level are optional company descriptions. This requires **Assign employee job profiles** and Personnel viewing authority; ordinary profile management or responsible-HR assignment is insufficient.

Different profiles can be assigned concurrently. **End assignment** retains its history. A later published revision does not automatically change an existing assignment. End the earlier assignment and add the intended revision with its effective dates. These assignments describe expected work, not confirmed proficiency. A successful review does not automatically change the employee's job assignment.

## Onboard a confirmed hire

Select **Onboarding** on the applied Personnel profile to [prepare and track the onboarding checklist](/personnel/onboarding).

## Employment records {#employment}

Open **Employment** on the person's Personnel profile to see recorded periods. Assigned HR with **Manage assigned offboarding** can choose **Record employment end**, enter the person's last day of employment and choose a departure reason. A private HR note is optional. **History** records who made the change and shows the reason and note to assigned HR with the offboarding permission. Organization access is managed separately.

Open [the offboarding checklist](/personnel/offboarding) from an ended employment period.

### Correct employment start date or verification source {#correct-verified-employment}

If the verified first day or source is wrong, assigned HR with **Manage people** can choose
**Propose employment correction**. Enter the corrected details, a reference to the agreement or
Personnel record you checked, and the reason for the change. A separate member with people
access and **Approve employment corrections** opens **Review employment correction** and chooses
**Confirm and apply correction** after checking the evidence.

An existing departure, checklist or probation record freezes the employment start for this
workflow. Ask the case owner to review the discrepancy before acting on it. Assigned HR can
still propose a change to the verification source. When the period changes during review,
withdraw the stale proposal and reopen Employment before submitting again. **History** retains
the initial record, proposal and decision with attribution. Evidence and reasons are visible to
assigned HR with **Manage people** and to permitted approvers.

## Record a unit or work location {#affiliations}

Use the person's **Affiliations** tab to [record a unit, work location or transfer](/personnel/affiliations).
Use **Managers** to [record a direct manager or handover](/personnel/managers).
Once an account is linked, the employee can use the same Personnel identity to
[request leave](/employee/leave) and [report time](/time-reporting/record).
