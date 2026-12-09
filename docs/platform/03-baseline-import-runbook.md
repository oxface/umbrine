# Stage and resume a baseline import

The [baseline CSV rules](02-data-and-content.md#import-and-onboarding) define the required templates, grants and per-file validation. For a larger import, stage smaller files and keep a progress ledger. The staging command uses Python 3 from a working checkout. It reads local files and writes batches to a new directory. Applying each batch still happens in the portal as the authorized operator.

## Stage the files

Prepare one versioned CSV per dataset in scope. Keep keys stable and put parent structure records before their children. Supply only the datasets to import.

```sh
python3 tools/baseline-import/prepare-baseline-import.py --output onboarding-batches \
  structure.csv people.csv employment.csv affiliations.csv managers.csv \
  customer-accounts.csv projects.csv project-assignments.csv
```

The command uses the template headers to identify the datasets. It bounds serialized batches to 250 records and 131,072 UTF-16 code units, including the header. Use `--rows-per-batch 200` for smaller previews. Records for the same person stay together for dated affiliations and manager assignments. If a single group exceeds the limits, review and prepare that group separately.

Keep the directory in the organization's approved working storage. The batch files contain the same customer data as the sources. The command creates the directory and its files readable only by the invoking account, whatever the umask; share them only deliberately, through approved storage or an explicit ACL on filesystems that do not honour POSIX modes. Keep **progress.csv** with the batch files so the next operator knows the order and can verify the bytes against each file's SHA-256. If staging stops before the command reports success, stage the sources again in a new directory before applying any files.

## Apply and resume

1. Select the intended organization. Work through **progress.csv** in order. Import people before verified employment, people and structure before dated relationships, and accounts and projects before project assignments.
2. Preview one batch in its documented import panel. Apply the reviewed preview only after every error is resolved. Mark its ledger row `applied` and record the verification time once the portal confirms the apply or a matching re-preview returns all records unchanged.
3. Resume at the first unconfirmed row. If an apply response was lost, preview the same file again. All unchanged rows confirm its current records. Unexpected creates or updates warrant checking the previous attempt and any intervening edits before applying again.
4. Correct failed records using the original source keys. Preview the corrected batch. Retain its new checksum with the ledger entry so subsequent operators can identify the reviewed file. Review any change involving published relationships across more than one person together to preserve the intended schedules.
5. Reconcile the completed ledger with the imported lists and relationship timelines. Record any datasets left out of the intended baseline.

Increasing the file limit would reduce the number of clicks. Separate previews and a ledger give operators an explicit recovery point after a later file fails. Each file keeps its existing atomic apply and business history.

## Representative small-batch run

A synthetic 320-person migration with 640 affiliations, 319 managers and 197 project assignments uses at least 14 files at the 200-record setting across all eight datasets. The operator can stop after the people and structure phases, verify the ledger and resume with the dated relationships. An unchanged replay matches the original source keys.
