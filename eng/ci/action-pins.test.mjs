import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import path from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { parse } from 'yaml';

const root = fileURLToPath(new URL('../../', import.meta.url));
const entrypoints = ['.github/workflows/ci.yml', '.github/workflows/qualify-release.yml'];
const commitRef = /^[\w.-]+\/[\w.-]+(?:\/[\w.-]+)*@[a-f0-9]{40}$/;

function* actionReferences(document) {
  if (!document || typeof document !== 'object') return;

  for (const [key, value] of Object.entries(document)) {
    if (key === 'uses' && typeof value === 'string') yield value;
    else if (key !== 'env' && key !== 'with') yield* actionReferences(value);
  }
}

void test('validation and Release qualification call only commit-pinned external actions', () => {
  const pending = [...entrypoints];
  const visited = new Set();
  const unpinned = [];

  while (pending.length) {
    const file = pending.pop();
    if (visited.has(file)) continue;
    visited.add(file);

    for (const ref of actionReferences(parse(readFileSync(path.join(root, file), 'utf8')))) {
      if (ref.startsWith('./')) {
        const target = ref.slice(2);
        if (/\.ya?ml$/.test(target)) pending.push(target);
        else {
          const metadata = ['action.yml', 'action.yaml'].find((name) =>
            exists(path.join(target, name)),
          );
          assert.ok(metadata, `Missing local action metadata: ${ref}`);
          pending.push(path.join(target, metadata));
        }
      } else if (!commitRef.test(ref)) {
        unpinned.push(`${file}: ${ref}`);
      }
    }
  }

  assert.deepEqual(unpinned, [], 'Pin external action versions to full commit SHAs');
});

function exists(file) {
  try {
    readFileSync(path.join(root, file));
    return true;
  } catch (error) {
    if (error.code === 'ENOENT') return false;
    throw error;
  }
}
