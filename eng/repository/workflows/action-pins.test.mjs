import assert from 'node:assert/strict';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { parse } from 'yaml';

const root = fileURLToPath(new URL('../../../', import.meta.url));
const commitRef = /^[\w.-]+\/[\w.-]+(?:\/[\w.-]+)*@[a-f0-9]{40}$/;
const versionComment = /^# v\d+\.\d+\.\d+$/;

// Scan every workflow and composite action, including ones no required workflow calls:
// a pull_request_target or manually dispatched workflow runs with its own permissions.
function metadataFiles() {
  const workflows = readdirSync(path.join(root, '.github/workflows'))
    .filter((name) => /\.ya?ml$/.test(name))
    .map((name) => `.github/workflows/${name}`);
  const actionsDirectory = path.join(root, '.github/actions');
  const actions = existsSync(actionsDirectory)
    ? readdirSync(actionsDirectory, { withFileTypes: true })
        .filter((entry) => entry.isDirectory())
        .map((entry) => {
          const metadata = ['action.yml', 'action.yaml'].find((name) =>
            existsSync(path.join(actionsDirectory, entry.name, name)),
          );
          assert.ok(metadata, `Missing local action metadata: .github/actions/${entry.name}`);
          return `.github/actions/${entry.name}/${metadata}`;
        })
    : [];
  return [...workflows, ...actions];
}

function* actionReferences(document) {
  if (!document || typeof document !== 'object') return;

  for (const [key, value] of Object.entries(document)) {
    if (key === 'uses' && typeof value === 'string') yield value;
    else if (key !== 'env' && key !== 'with') yield* actionReferences(value);
  }
}

void test('every workflow and local action calls only commit-pinned external actions', () => {
  const files = metadataFiles();
  assert.ok(files.includes('.github/workflows/ci.yml'));
  const missing = [];
  const unpinned = [];
  const uncommented = [];

  for (const file of files) {
    const source = readFileSync(path.join(root, file), 'utf8');
    for (const ref of actionReferences(parse(source))) {
      if (ref.startsWith('./')) {
        const target = ref.slice(2);
        const exists = /\.ya?ml$/.test(target)
          ? existsSync(path.join(root, target))
          : ['action.yml', 'action.yaml'].some((name) => existsSync(path.join(root, target, name)));
        if (!exists) missing.push(`${file}: ${ref}`);
      } else if (!commitRef.test(ref)) unpinned.push(`${file}: ${ref}`);
    }

    // Renovate updates the SHA and its release comment together; keep both reviewable.
    for (const [index, line] of source.split('\n').entries()) {
      const match = /^\s*(?:-\s+)?uses:\s+(?!\.\/)(\S+)\s*(.*)$/.exec(line);
      if (match && !versionComment.test(match[2]))
        uncommented.push(`${file}:${index + 1}: ${match[1]}`);
    }
  }

  assert.deepEqual(missing, [], 'Local actions and reusable workflows must exist');
  assert.deepEqual(unpinned, [], 'Pin external action versions to full commit SHAs');
  assert.deepEqual(uncommented, [], 'Annotate pinned actions with their # vX.Y.Z release');
});

void test('every uploaded artifact declares a short retention', () => {
  const uploads = [];
  for (const file of metadataFiles()) {
    const document = parse(readFileSync(path.join(root, file), 'utf8'));
    for (const [id, job] of Object.entries(document.jobs ?? {}))
      for (const step of job.steps ?? [])
        if (String(step.uses).startsWith('actions/upload-artifact@'))
          uploads.push([
            `${file}:${id}:${step.with?.name ?? step.with?.path}`,
            step.with?.['retention-days'],
          ]);
  }
  assert.ok(uploads.length > 0);
  for (const [upload, days] of uploads)
    assert.ok(Number.isInteger(days) && days >= 1 && days <= 7, `${upload} retention: ${days}`);
});
