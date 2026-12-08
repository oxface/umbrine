"""Stage baseline CSV batches for Umbrine's normal preview and apply workflow."""

import argparse
import csv
import hashlib
import io
import os
import re
from pathlib import Path


TEMPLATES = {
    "structure": "structure_source_key_v1,kind,name,parent_source_key",
    "people": "person_source_key_v1,display_name,contact_email",
    "employment": "person_source_key_v1,starts_on,verification_source",
    "affiliations": (
        "affiliation_source_key_v1,person_source_key,structure_source_key,starts_on,ends_on"
    ),
    "managers": (
        "manager_assignment_source_key_v1,person_source_key,manager_source_key,starts_on,ends_on"
    ),
    "customer-accounts": "customer_account_source_key_v1,name",
    "projects": "project_source_key_v1,name,customer_account_source_key",
    "project-assignments": (
        "project_assignment_source_key_v1,project_source_key,person_source_key,"
        "responsibility,starts_on,ends_on"
    ),
}
MAX_ROWS = 250
MAX_CHARACTERS = 131_072
SOURCE_KEY = re.compile(r"[A-Za-z0-9_.-]{1,80}")


def read_dataset(path):
    with path.open(encoding="utf-8-sig", newline="") as source:
        reader = csv.reader(source, strict=True)
        header = next(reader, [])
        dataset = next((key for key, cols in TEMPLATES.items() if cols.split(",") == header), None)
        if dataset is None:
            raise ValueError(f"{path}: use an unmodified Umbrine baseline template header.")

        rows = []
        seen = set()
        for row in reader:
            if not row or (len(row) == 1 and not row[0].strip()):
                continue

            source_key = row[0].strip()
            if len(row) != len(header) or any("\0" in field for field in row):
                raise ValueError(f"{path}:{reader.line_num}: malformed record.")
            if not SOURCE_KEY.fullmatch(source_key) or source_key in seen:
                raise ValueError(f"{path}:{reader.line_num}: invalid or repeated source key.")

            seen.add(source_key)
            rows.append(row)

    if not rows:
        raise ValueError(f"{path}: the file has no data records.")

    return dataset, header, rows


def csv_line(fields):
    output = io.StringIO(newline="")
    csv.writer(output).writerow(fields)
    return output.getvalue()


def utf16_length(text):
    return len(text.encode("utf-16-le")) // 2


def batches(dataset, header, rows, limit):
    header_line = csv_line(header)
    header_size = utf16_length(header_line)
    if dataset in {"affiliations", "managers"}:
        related = {}
        for row in rows:
            related.setdefault(row[1].strip(), []).append(row)
        groups = related.values()
    else:
        groups = ([row] for row in rows)

    pending = []
    pending_size = header_size
    for group in groups:
        lines = [csv_line(row) for row in group]
        size = sum(utf16_length(line) for line in lines)
        if len(lines) > limit or header_size + size > MAX_CHARACTERS:
            raise ValueError(
                f"{dataset}: the record group starting at {group[0][0]} exceeds the batch limit."
            )
        if len(pending) + len(lines) > limit or pending_size + size > MAX_CHARACTERS:
            yield len(pending), header_line + "".join(pending)
            pending = []
            pending_size = header_size

        pending.extend(lines)
        pending_size += size

    if pending:
        yield len(pending), header_line + "".join(pending)


def private_file(path, mode, **options):
    # Create exclusively with owner-only permissions; a permissive umask cannot widen 0o600.
    descriptor = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
    return os.fdopen(descriptor, mode, **options)


def stage(sources, output, limit):
    datasets = {}
    for source in sources:
        dataset, header, rows = read_dataset(source)
        if dataset in datasets:
            raise ValueError(f"Supply one source file for {dataset}.")
        datasets[dataset] = (header, rows)

    staged = []
    for dataset in TEMPLATES:
        if dataset not in datasets:
            continue

        header, rows = datasets[dataset]
        for number, (count, content) in enumerate(batches(dataset, header, rows, limit), 1):
            name = f"{len(staged) + 1:03d}-{dataset}-{number:02d}.csv"
            staged.append((dataset, name, count, content.encode("utf-8")))

    # Staged files hold the same customer data as the sources: owner-only, whatever the umask.
    output.mkdir(parents=True)
    output.chmod(0o700)
    for _, name, _, content in staged:
        with private_file(output / name, "wb") as batch:
            batch.write(content)

    with private_file(output / "progress.csv", "w", encoding="utf-8", newline="") as progress:
        ledger = csv.writer(progress)
        ledger.writerow(["dataset", "file", "records", "sha256", "status", "verified_at"])
        for dataset, name, count, content in staged:
            ledger.writerow(
                [dataset, name, count, hashlib.sha256(content).hexdigest(), "pending", ""]
            )

    return len(staged)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--output", type=Path, required=True, help="New directory for batches and progress"
    )
    parser.add_argument("--rows-per-batch", type=int, default=MAX_ROWS)
    parser.add_argument(
        "source", type=Path, nargs="+", help="One versioned CSV file per supplied dataset"
    )
    args = parser.parse_args()
    if not 1 <= args.rows_per_batch <= MAX_ROWS:
        parser.error(f"--rows-per-batch must be from 1 to {MAX_ROWS}")

    try:
        count = stage(args.source, args.output, args.rows_per_batch)
    except (ValueError, OSError, csv.Error) as error:
        parser.exit(1, f"{error}\n")

    print(f"Staged {count} batch files. Apply them in the order shown in {args.output / 'progress.csv'}.")


if __name__ == "__main__":
    main()
